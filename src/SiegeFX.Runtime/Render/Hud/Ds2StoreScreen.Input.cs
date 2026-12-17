using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2StoreScreen
{
    int _hoverStock = -1;
    int _pressStock = -1;

    static int TabFromWidget(string name)
    {
        if (!name.StartsWith("tab_item_", StringComparison.OrdinalIgnoreCase)) return -1;
        if (!int.TryParse(name["tab_item_".Length..], out int n)) return -1;
        return n >= 1 && n <= TabCount ? n - 1 : -1;
    }

    static bool IsButtonName(string name) =>
        name is "button_close" or "button_page_left" or "button_page_right"
            or "button_sell_all" || TabFromWidget(name) >= 0;

    Ds2PanelWidget? HitButton(Ds2PanelRenderer r, int vw, int vh, float px, float py) =>
        r.Hit(_doc, vw, vh, px, py, w => IsButtonName(w.Name));

    public Ds2PanelWidget? HitButton(int vw, int vh, float px, float py) =>
        Ds2PanelRenderer.HitDocument(_doc, vw, vh, px, py, w => IsButtonName(w.Name));

    public int HitStock(int vw, int vh, float px, float py)
    {
        if (!IsOpen) return -1;
        Layout(vw, vh);
        return HitCell(px, py);
    }

    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py)
    {
        if (!IsOpen) return;
        Layout(vw, vh);
        var widget = HitButton(r, vw, vh, px, py);
        HoverName = widget?.Name;
        _hoverStock = widget is null ? HitCell(px, py) : -1;
    }

    public bool OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py)
    {
        if (!IsOpen || _vendor is null) return false;
        Layout(vw, vh);
        if (px < FrameRect(vw, vh).X0) return false;
        var widget = HitButton(r, vw, vh, px, py);
        PressedName = widget?.Name;
        _pressStock = widget is null ? HitCell(px, py) : -1;
        return true;
    }

    public Ds2StoreResult OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py)
    {
        if (!IsOpen || _vendor is null) return Ds2StoreResult.None;
        Layout(vw, vh);
        var widget = HitButton(r, vw, vh, px, py);
        string? pressed = PressedName;
        int pressedStock = _pressStock;
        PressedName = null;
        _pressStock = -1;

        if (widget is not null && string.Equals(widget.Name, pressed, StringComparison.Ordinal))
        {
            int tab = TabFromWidget(widget.Name);
            if (tab >= 0)
            {
                if (tab != SelectedTab) { SelectedTab = tab; Page = 0; }
                HoverName = widget.Name;
                return Ds2StoreResult.None;
            }
            switch (widget.Name)
            {
                case "button_page_left":
                    if (Page > 0) Page--;
                    return Ds2StoreResult.None;
                case "button_page_right":
                    if (Page + 1 < _pageCount) Page++;
                    return Ds2StoreResult.None;
                case "button_close":
                    Close();
                    return new Ds2StoreResult(Ds2StoreAction.Close);
                case "button_sell_all":
                    return SellAllEnabled
                        ? new Ds2StoreResult(Ds2StoreAction.SellAll)
                        : Ds2StoreResult.None;
            }
        }
        if (widget is null && pressedStock >= 0)
        {
            int hit = HitCell(px, py);
            if (hit == pressedStock && hit >= 0)
                return new Ds2StoreResult(Ds2StoreAction.Buy, hit);
        }
        return Ds2StoreResult.None;
    }

    public Ds2StoreResult OnKey(Ds2StoreKey key, int vw, int vh)
    {
        if (!IsOpen) return Ds2StoreResult.None;
        Layout(vw, vh);
        switch (key)
        {
            case Ds2StoreKey.Escape:
                Close();
                return new Ds2StoreResult(Ds2StoreAction.Close);
            case Ds2StoreKey.Left:
                SelectedTab = (SelectedTab + TabCount - 1) % TabCount;
                Page = 0;
                return Ds2StoreResult.None;
            case Ds2StoreKey.Right:
                SelectedTab = (SelectedTab + 1) % TabCount;
                Page = 0;
                return Ds2StoreResult.None;
            case Ds2StoreKey.PageUp:
                if (Page > 0) Page--;
                return Ds2StoreResult.None;
            case Ds2StoreKey.PageDown:
                if (Page + 1 < _pageCount) Page++;
                return Ds2StoreResult.None;
            default:
                return Ds2StoreResult.None;
        }
    }
}
