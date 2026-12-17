using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2PanelRenderer
{
    void DrawFrame(Ds2PanelWidget w, IconRenderer? icons, int vw, int vh,
        Ds2UiTransform xf, Ds2UiRect r, Vector4 tint, bool disabled, Ds2PanelState state)
    {
        if (icons is null) return;
        string? grid = state.Grid?.Invoke(w) ?? w.GridBackground;
        if (grid is null && w.Kind is Ds2PanelKind.EditBox or Ds2PanelKind.ListBox or Ds2PanelKind.ComboBox)
            grid = "ui_c_textbox";
        string? tex = state.Texture?.Invoke(w) ?? w.Texture;
        if (grid is not null && DrawGrid(icons, vw, vh, grid,
                (int)MathF.Round(r.X0), (int)MathF.Round(r.Y0),
                (int)MathF.Round(r.Width), (int)MathF.Round(r.Height), tint, xf.Scale))
            return;
        if (tex is not null)
            DrawTexture(icons, vw, vh, tex, r, tint, w.Uv, w.TileUv, w.Rotation);
    }

    void DrawButton(Ds2PanelWidget w, IconRenderer? icons, int vw, int vh, Ds2UiTransform xf,
        Ds2UiRect r, Vector4 tint, bool hover, bool pressed, bool checkedNow,
        bool disabled, Ds2PanelState state)
    {
        if (icons is null) return;
        string? grid = null, tex = null;
        if (disabled && (w.DisabledGrid is not null || w.DisabledTexture is not null))
        { grid = w.DisabledGrid; tex = w.DisabledTexture; }
        else if (w.Kind == Ds2PanelKind.Tab && checkedNow)
        {
            grid = hover && w.CheckedHoverGrid is not null ? w.CheckedHoverGrid : w.CheckedGrid;
            tex = hover && w.CheckedHoverTexture is not null ? w.CheckedHoverTexture : w.CheckedTexture;
            if (grid is null && tex is null) { grid = w.GridBackground; tex = w.Texture; }
        }
        else if (pressed && (w.DownGrid is not null || w.DownTexture is not null))
        { grid = w.DownGrid; tex = w.DownTexture; }
        else if (hover && (w.HoverGrid is not null || w.HoverTexture is not null))
        { grid = w.HoverGrid; tex = w.HoverTexture; }
        grid ??= w.GridBackground;
        tex ??= w.Texture;
        grid = state.Grid?.Invoke(w) ?? grid;
        tex = state.Texture?.Invoke(w) ?? tex;
        if (grid is not null && DrawGrid(icons, vw, vh, grid,
                (int)MathF.Round(r.X0), (int)MathF.Round(r.Y0),
                (int)MathF.Round(r.Width), (int)MathF.Round(r.Height), tint, xf.Scale))
            return;
        if (tex is not null)
            DrawTexture(icons, vw, vh, tex, r, tint, w.Uv, w.TileUv, w.Rotation);
    }

    void DrawCheckbox(Ds2PanelWidget w, IconRenderer? icons, int vw, int vh,
        Ds2UiTransform xf, Vector4 tint, bool checkedNow, bool disabled, Ds2PanelState state)
    {
        if (icons is null) return;
        var r = xf.Map(w.Rect);
        string? tex = checkedNow
            ? (w.CheckTexture ?? w.CheckedTexture ?? w.Texture)
            : w.Texture;
        if (disabled && w.DisabledTexture is not null) tex = w.DisabledTexture;
        if (tex is null) tex = checkedNow ? "b_gui_el_checkbox-up" : "b_gui_el_checkbox-down";
        DrawTexture(icons, vw, vh, state.Texture?.Invoke(w) ?? tex, r, tint, null, false,
            w.Rotation);
    }

    void DrawCombo(Ds2PanelWidget w, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        Ds2UiTransform xf, Ds2UiRect r, Vector4 tint, Ds2PanelState state)
    {
        if (icons is null) return;
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int ww = (int)MathF.Round(r.Width), hh = (int)MathF.Round(r.Height);
        if (!DrawGrid(icons, vw, vh, "ui_c_textbox", x, y, ww, hh, tint, xf.Scale))
            DrawTexture(icons, vw, vh, "b_gui_el_8pxbox-alpha154", r, tint);
        int arrow = Math.Max(1, (int)MathF.Round(16 * xf.Scale));
        arrow = Math.Min(arrow, hh);
        DrawTexture(icons, vw, vh, "b_gui_el_scrolldown-up",
            new Ds2UiRect(r.X1 - arrow, r.Y0, r.X1, r.Y0 + arrow), tint);
        string? val = state.Text?.Invoke(w) ?? w.Text;
        if (text is null || string.IsNullOrEmpty(val)) return;
        string font = w.FontType ?? DefaultFont;
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        int pad = Math.Max(2, (int)MathF.Round(5 * xf.Scale));
        int th = text.LineHeightOf(font) * ts;
        text.DrawString(font, vw, vh, val, x + pad, y + Math.Max(0, (hh - th) / 2), tint, ts);
    }

    void DrawSlider(Ds2PanelWidget w, IconRenderer? icons, int vw, int vh,
        Ds2UiTransform xf, Ds2UiRect r, Vector4 tint, bool disabled, Ds2PanelState state)
    {
        if (icons is null) return;
        string? track = w.Texture ?? "b_gui_el_slider-mid";
        var uv = w.Uv ?? Ds2UiUv.Full;
        DrawTexture(icons, vw, vh, track, r, tint, uv, tiled: true, w.Rotation);
        float frac = Math.Clamp(state.SliderFraction?.Invoke(w) ?? 0f, 0f, 1f);
        if (disabled) return;
        int gh = Math.Max(1, (int)MathF.Round(r.Height));
        int gw = Math.Max(1, (int)MathF.Round(Math.Min(r.Width, gh)));
        int gx = (int)MathF.Round(r.X0 + (r.Width - gw) * frac);
        DrawTexture(icons, vw, vh, "b_gui_el_slider-grip-up",
            new Ds2UiRect(gx, r.Y0, gx + gw, r.Y1), White);
    }
}
