using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2StoreScreen
{
    const int GridCols = 8;
    const int GridRows = 13;

    public Ds2UiRect GridRect(int vw, int vh)
    {
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        var grid = _doc.Find("gridbox_store");
        return xf.Map(grid?.Rect ?? new Ds2UiRect(536, 131, 792, 547));
    }

    public Ds2UiRect FrameRect(int vw, int vh)
    {
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        var bg = _doc.Find("window_background");
        return xf.Map(bg?.Rect ?? new Ds2UiRect(531, 0, 802, 552));
    }

    void Layout(int vw, int vh)
    {
        _placed.Clear();
        var gridRect = GridRect(vw, vh);
        var occupied = new bool[GridCols, GridRows];
        int page = 0;
        int targetPage = Page;

        void ResetGrid() => Array.Clear(occupied);
        bool TryPlace(int w, int h, out int cx, out int cy)
        {
            for (int y = 0; y + h <= GridRows; y++)
                for (int x = 0; x + w <= GridCols; x++)
                {
                    bool free = true;
                    for (int dy = 0; dy < h && free; dy++)
                        for (int dx = 0; dx < w && free; dx++)
                            if (occupied[x + dx, y + dy]) free = false;
                    if (!free) continue;
                    for (int dy = 0; dy < h; dy++)
                        for (int dx = 0; dx < w; dx++)
                            occupied[x + dx, y + dy] = true;
                    cx = x;
                    cy = y;
                    return true;
                }
            cx = cy = 0;
            return false;
        }

        foreach (var (idx, item) in StockForTab(SelectedTab))
        {
            var (fw, fh) = VendorPanel.Footprint?.Invoke(item.ItemReference) ?? (1, 1);
            fw = Math.Clamp(fw, 1, GridCols);
            fh = Math.Clamp(fh, 1, GridRows);
            if (!TryPlace(fw, fh, out int cx, out int cy))
            {
                page++;
                ResetGrid();
                TryPlace(fw, fh, out cx, out cy);
            }
            if (page != targetPage) continue;
            float x0 = gridRect.X0 + gridRect.Width * cx / GridCols;
            float y0 = gridRect.Y0 + gridRect.Height * cy / GridRows;
            float x1 = gridRect.X0 + gridRect.Width * (cx + fw) / GridCols;
            float y1 = gridRect.Y0 + gridRect.Height * (cy + fh) / GridRows;
            _placed.Add(new Ds2StoreCell(idx, new Ds2UiRect(
                MathF.Round(x0), MathF.Round(y0), MathF.Round(x1), MathF.Round(y1))));
        }
        _pageCount = Math.Max(1, page + 1);
        if (Page >= _pageCount)
        {
            Page = _pageCount - 1;
            Layout(vw, vh);
        }
    }

    int HitCell(float px, float py)
    {
        foreach (var cell in _placed)
            if (cell.Rect.Contains(px, py)) return cell.StockIndex;
        return -1;
    }
}
