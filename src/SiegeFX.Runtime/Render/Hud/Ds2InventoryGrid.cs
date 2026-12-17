using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Grid box authored in DS2's character_grids.gas (5 columns x 13 rows,
/// 32px cells at 366,132..526,548 in 800x600 space).</summary>
internal sealed class Ds2InventoryGridSpec
{
    public int Columns { get; init; } = 5;
    public int Rows { get; init; } = 13;
    public float CellWidth { get; init; } = 32f;
    public float CellHeight { get; init; } = 32f;
    public Ds2UiRect Rect { get; init; } = new(366, 132, 526, 548);

    public static Ds2InventoryGridSpec Parse(string? gasText)
    {
        var spec = new Ds2InventoryGridSpec();
        if (string.IsNullOrWhiteSpace(gasText)) return spec;
        GasDocument doc;
        try { doc = GasDocument.Parse(gasText); }
        catch { return spec; }
        foreach (var root in doc.Roots)
        {
            var found = Search(root, spec);
            if (found is not null) return found;
        }
        return spec;
    }

    static Ds2InventoryGridSpec? Search(GasNode node, Ds2InventoryGridSpec fallback)
    {
        var (kind, _) = Ds2PanelLibrary.ParseHeader(node.Header);
        if (string.Equals(kind, "gridbox", StringComparison.OrdinalIgnoreCase))
        {
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Ds2PanelLibrary.CollectAttrs(node, attrs);
            int I(string k, int d) => attrs.TryGetValue(k, out var v)
                && int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : d;
            float F(string k, float d) => attrs.TryGetValue(k, out var v)
                && float.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : d;
            int cols = I("columns", 0), rows = I("rows", 0);
            if (cols > 0 && rows > 0)
            {
                var rect = Ds2PanelLibrary.ParseRect(attrs.TryGetValue("rect", out var rv) ? rv : null)
                           ?? fallback.Rect;
                return new Ds2InventoryGridSpec
                {
                    Columns = cols, Rows = rows,
                    CellWidth = F("box_width", fallback.CellWidth),
                    CellHeight = F("box_height", fallback.CellHeight),
                    Rect = rect,
                };
            }
        }
        foreach (var child in node.Children)
        {
            var hit = Search(child, fallback);
            if (hit is not null) return hit;
        }
        return null;
    }

    public Ds2UiRect CellRect(Ds2UiTransform xf, int col, int row)
    {
        float x = Rect.X0 + col * CellWidth;
        float y = Rect.Y0 + row * CellHeight;
        return xf.Map(new Ds2UiRect(x, y, x + CellWidth, y + CellHeight));
    }

    public Ds2UiRect CellRect(int viewportW, int viewportH, int col, int row) =>
        CellRect(Ds2UiTransform.Fit(viewportW, viewportH), col, row);

    public bool TryCellAt(Ds2UiTransform xf, float px, float py, out int col, out int row)
    {
        var (ax, ay) = xf.Unmap(px, py);
        return TryCellAtAuthored(ax, ay, out col, out row);
    }

    public bool TryCellAtAuthored(float x, float y, out int col, out int row)
    {
        col = (int)MathF.Floor((x - Rect.X0) / MathF.Max(1f, CellWidth));
        row = (int)MathF.Floor((y - Rect.Y0) / MathF.Max(1f, CellHeight));
        return col >= 0 && row >= 0 && col < Columns && row < Rows;
    }
}

internal sealed partial class Ds2InventoryGrid
{
    public Ds2InventoryGridSpec Spec { get; }
    public Ds2UiRect PanelBounds { get; }
    readonly List<(int Row, int Col)> _placements = new();
    int _dragIndex = -1;
    int _mouseX, _mouseY;

    public Ds2InventoryGrid(Ds2InventoryGridSpec spec, Ds2UiRect? panelBounds = null)
    {
        Spec = spec;
        PanelBounds = panelBounds ?? spec.Rect;
    }

    public int PlacementCount => _placements.Count;
    public int DragIndex => _dragIndex;
    public bool IsDragging => _dragIndex >= 0;
    public int MouseX => _mouseX;
    public int MouseY => _mouseY;
    public (int Row, int Col) PlacementAt(int index) =>
        index >= 0 && index < _placements.Count ? _placements[index] : (-1, -1);

    public void NotifyItemAdded() => _placements.Add((-1, -1));

    public void NotifyItemRemoved(int index)
    {
        if (index < 0 || index >= _placements.Count) return;
        _placements.RemoveAt(index);
        if (_dragIndex == index) _dragIndex = -1;
        else if (_dragIndex > index) _dragIndex--;
    }

    public void Reset() { _placements.Clear(); _dragIndex = -1; }

    public void EnsurePlacements(int itemCount)
    {
        while (_placements.Count < itemCount) _placements.Add((-1, -1));
        if (_placements.Count > itemCount)
        {
            _placements.RemoveRange(itemCount, _placements.Count - itemCount);
            if (_dragIndex >= itemCount) _dragIndex = -1;
        }
    }
}
