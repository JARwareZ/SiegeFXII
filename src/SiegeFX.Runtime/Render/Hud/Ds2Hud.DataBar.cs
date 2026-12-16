using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    static readonly Ds2UiRect FullUv = new(0f, 0f, 1f, 1f);
    static readonly Vector4 White = Vector4.One;

    /// <summary>Draw one DS2 widget texture. DS2 GAS uvcoords are bottom-up
    /// like DS1 raw textures, so V is flipped to visual top-down for the
    /// shared IconRenderer.</summary>
    internal void DrawTex(IconRenderer icons, int vw, int vh, string? texName,
        Ds2UiRect rect, Ds2UiTransform t, Vector4 tint, Ds2UiRect? gasUv = null)
    {
        var tex = Tex(texName);
        if (tex is null) return;
        var r = t.Map(rect);
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int w = (int)MathF.Round(r.Width), h = (int)MathF.Round(r.Height);
        if (w <= 0 || h <= 0) return;
        var uv = gasUv ?? FullUv;
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint,
            uv.X0, 1f - uv.Y1, uv.X1, 1f - uv.Y0);
    }

    internal void DrawClippedTex(IconRenderer icons, int vw, int vh, string? texName,
        Ds2UiRect rect, Ds2UiTransform t, Ds2UiRect gasUv, float frac, Vector4 tint)
    {
        var tex = Tex(texName);
        if (tex is null) return;
        frac = Math.Clamp(frac, 0f, 1f);
        if (frac <= 0f) return;
        var r = t.Map(rect);
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int w = (int)MathF.Round(r.Width * frac);
        int h = (int)MathF.Round(r.Height);
        if (w <= 0 || h <= 0) return;
        float u1 = gasUv.X0 + (gasUv.X1 - gasUv.X0) * frac;
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint,
            gasUv.X0, 1f - gasUv.Y1, u1, 1f - gasUv.Y0);
    }

    public void DrawDataBar(IconRenderer icons, TextRenderer? text, int vw, int vh,
        bool paused, bool labelsOn)
    {
        var t = Ds2UiTransform.Fit(vw, vh);
        foreach (var w in _dataBar.Widgets)
        {
            if (!w.Visible || w.Kind == Ds2UiWidgetKind.Text) continue;
            var texName = ResolveDataBarTexture(w, labelsOn);
            if (string.IsNullOrEmpty(texName)) continue;
            DrawTex(icons, vw, vh, texName, w.Rect, t,
                new Vector4(1f, 1f, 1f, w.Alpha), w.Uv ?? FullUv);
        }
        if (paused) DrawDataBarPauseOverlay(icons, text, vw, vh, t);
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
        Ds2UiTransform t)
    {
        var bg = _dataBarByName.GetValueOrDefault("text_pause_bg");
        if (bg is not null && !string.IsNullOrEmpty(bg.Texture))
            DrawTex(icons, vw, vh, bg.Texture, bg.Rect, t,
                new Vector4(1f, 1f, 1f, bg.Alpha), bg.Uv ?? FullUv);
        var label = _dataBarByName.GetValueOrDefault("text_pause");
        if (text is null || label?.Text is not { Length: > 0 } s) return;
        var r = t.Map(label.Rect);
        string font = label.FontType ?? "b_gui_fnt_22p_ringbearer-gold";
        int ts = Math.Max(1, (int)MathF.Round(t.Scale));
        int w = text.MeasureWidth(font, s) * ts;
        int h = text.LineHeightOf(font) * ts;
        int x = (int)MathF.Round(r.X0 + (r.Width - w) * 0.5f);
        int y = (int)MathF.Round(r.Y0 + (r.Height - h) * 0.5f);
        text.DrawString(font, vw, vh, s, x, y, White, ts);
    }
}
