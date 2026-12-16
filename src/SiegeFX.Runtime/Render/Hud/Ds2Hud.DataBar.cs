using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    static readonly Vector4 White = Vector4.One;

    /// <summary>Draw one DS2 widget texture. DS2 GAS uvcoords are bottom-up,
    /// converted to visual top-down once through <see cref="Ds2UiUv"/> before
    /// handing them to the shared IconRenderer.</summary>
    internal void DrawTex(IconRenderer icons, int vw, int vh, string? texName,
        Ds2UiWidget widget, Ds2UiLayout layout, Vector4 tint)
    {
        var tex = Tex(texName);
        if (tex is null) return;
        var r = layout.Map(widget);
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int w = (int)MathF.Round(r.Width), h = (int)MathF.Round(r.Height);
        if (w <= 0 || h <= 0) return;
        var gasUv = layout.MapUv(widget, widget.Uv ?? Ds2UiUv.Full);
        var uv = Ds2UiUv.ToVisualTopDown(gasUv);
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint,
            uv.X0, uv.Y0, uv.X1, uv.Y1);
    }

    internal void DrawClippedTex(IconRenderer icons, int vw, int vh, string? texName,
        Ds2UiWidget widget, Ds2UiLayout layout, float frac, Vector4 tint)
    {
        var tex = Tex(texName);
        if (tex is null) return;
        frac = Math.Clamp(frac, 0f, 1f);
        if (frac <= 0f) return;
        var r = layout.Map(widget);
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int w = (int)MathF.Round(r.Width * frac);
        int h = (int)MathF.Round(r.Height);
        if (w <= 0 || h <= 0) return;
        var gasUv = layout.MapUv(widget, widget.Uv ?? Ds2UiUv.Full);
        float u1 = gasUv.X0 + (gasUv.X1 - gasUv.X0) * frac;
        var uv = Ds2UiUv.ToVisualTopDown(new Ds2UiRect(gasUv.X0, gasUv.Y0, u1, gasUv.Y1));
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint,
            uv.X0, uv.Y0, uv.X1, uv.Y1);
    }

    public void DrawDataBar(IconRenderer icons, TextRenderer? text, int vw, int vh,
        bool paused, bool labelsOn)
    {
        var layout = Ds2UiLayout.ForHud(vw, vh);
        foreach (var w in _dataBar.Widgets)
        {
            if (!w.Visible || w.Kind == Ds2UiWidgetKind.Text) continue;
            var texName = ResolveDataBarTexture(w, labelsOn);
            if (string.IsNullOrEmpty(texName)) continue;
            DrawTex(icons, vw, vh, texName, w, layout,
                new Vector4(1f, 1f, 1f, w.Alpha));
        }
        if (paused) DrawDataBarPauseOverlay(icons, text, vw, vh, layout);
    }

    string? ResolveDataBarTexture(Ds2UiWidget w, bool labelsOn)
    {
        var root = FindActionAncestor(_dataBar, w);
        bool hover = root is not null && string.Equals(HoveredName, root.Name, StringComparison.Ordinal);
        bool press = root is not null && string.Equals(PressedName, root.Name, StringComparison.Ordinal);
        var tex = w.Texture;
        if (w.Kind == Ds2UiWidgetKind.Checkbox && !string.IsNullOrEmpty(w.CheckAction))
        {
            if (labelsOn)
                tex = press ? w.CheckedDownTexture ?? w.CheckedTexture ?? tex
                    : hover ? w.CheckedHoverTexture ?? w.CheckedTexture ?? tex
                            : w.CheckedTexture ?? tex;
            else
                tex = press ? w.DownTexture ?? tex : hover ? w.HoverTexture ?? tex : tex;
            return tex;
        }
        if (press && w.DownTexture is not null) return w.DownTexture;
        if (hover && w.HoverTexture is not null) return w.HoverTexture;
        return tex;
    }

    void DrawDataBarPauseOverlay(IconRenderer icons, TextRenderer? text, int vw, int vh,
        Ds2UiLayout layout)
    {
        var bg = _dataBarByName.GetValueOrDefault("text_pause_bg");
        if (bg is not null && !string.IsNullOrEmpty(bg.Texture))
            DrawTex(icons, vw, vh, bg.Texture, bg, layout,
                new Vector4(1f, 1f, 1f, bg.Alpha));
        var label = _dataBarByName.GetValueOrDefault("text_pause");
        if (text is null || label?.Text is not { Length: > 0 } s) return;
        var r = layout.Map(label);
        string font = label.FontType ?? "b_gui_fnt_22p_ringbearer-gold";
        int ts = Math.Max(1, (int)MathF.Round(layout.Scale));
        int w = text.MeasureWidth(font, s) * ts;
        int h = text.LineHeightOf(font) * ts;
        int x = (int)MathF.Round(r.X0 + (r.Width - w) * 0.5f);
        int y = (int)MathF.Round(r.Y0 + (r.Height - h) * 0.5f);
        text.DrawString(font, vw, vh, s, x, y, White, ts);
    }
}
