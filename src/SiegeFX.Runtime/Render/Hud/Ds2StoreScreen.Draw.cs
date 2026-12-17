using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2StoreScreen
{
    static readonly Vector4 White = Vector4.One;

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        Func<string, GlTexture?>? itemIcon, int vw, int vh, long playerGold)
    {
        _ = playerGold;
        if (!IsOpen || _vendor is null || icons is null) return;
        Layout(vw, vh);
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => w.Name == $"tab_item_{SelectedTab + 1}",
            Disabled = w =>
                (w.Name == "button_page_left" && Page <= 0)
                || (w.Name == "button_page_right" && Page + 1 >= _pageCount)
                || (w.Name == "button_sell_all" && !SellAllEnabled),
            Text = w => w.Name switch
            {
                "text_store_name" => _vendor.ScreenName,
                "text_selected_tab" => TabLabel(SelectedTab),
                "text_page_numbers" => $"Page {Page + 1:00} of {Math.Max(1, _pageCount):00}",
                _ => null,
            },
            Texture = w => w.Name == "window_portrait_default"
                && !string.IsNullOrWhiteSpace(PortraitTexture) ? PortraitTexture : null,
        };
        r.DrawDocument(icons, text, null, _doc, vw, vh, state);

        foreach (var cell in _placed)
        {
            int x = (int)MathF.Round(cell.Rect.X0);
            int y = (int)MathF.Round(cell.Rect.Y0);
            int w = Math.Max(1, (int)MathF.Round(cell.Rect.Width));
            int h = Math.Max(1, (int)MathF.Round(cell.Rect.Height));
            if (cell.StockIndex == _hoverStock)
                r.DrawGrid(icons, vw, vh, "ui_c_selection", x, y, w, h,
                    new Vector4(1f, 1f, 1f, 0.75f), xf.Scale);
            var item = _vendor.Stock[cell.StockIndex];
            var tex = itemIcon?.Invoke(item.ItemReference);
            if (tex is not null)
                icons.DrawIcon(vw, vh, tex, x, y, w, h, White);
        }
    }
}
