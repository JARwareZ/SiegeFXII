using System.Numerics;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Small draw helpers shared by the DS2 character tabs, paperdoll,
/// inventory and spellbook panels. Everything samples DS2 GAS widget textures
/// through Ds2PanelRenderer/Ds2UiUv; no custom chrome is generated.</summary>
internal static class Ds2CharacterDraw
{
    public static readonly Vector4 White = Vector4.One;
    public static readonly Vector4 SelectedInk = new(1f, 1f, 0f, 1f);
    public static readonly Vector4 DisabledInk = new(0.5f, 0.5f, 0.5f, 1f);

    public static void DrawWidgetTexture(Ds2PanelRenderer r, IconRenderer icons,
        int vw, int vh, Ds2PanelWidget w, Ds2UiTransform xf, Vector4 tint)
    {
        if (string.IsNullOrEmpty(w.Texture)) return;
        r.DrawTexture(icons, vw, vh, w.Texture, xf.Map(w.Rect), tint, w.Uv, w.TileUv, w.Rotation);
    }

    /// <summary>Draw a status-bar widget clipped horizontally to <paramref name="fraction"/>
    /// (GAS dynamic_edge = right). Handles tiled atlas strips (uvcoords span &gt; 1)
    /// and stretched progress images with the same UV crop.</summary>
    public static void DrawClippedBar(Ds2PanelRenderer r, IconRenderer? icons,
        int vw, int vh, Ds2PanelWidget w, Ds2UiTransform xf, float fraction, Vector4 tint)
    {
        if (icons is null || string.IsNullOrEmpty(w.Texture)) return;
        fraction = Math.Clamp(fraction, 0f, 1f);
        if (fraction <= 0f) return;
        var rr = xf.Map(w.Rect);
        float width = rr.Width * fraction;
        if (width <= 0f) return;
        var uv = w.Uv ?? Ds2UiUv.Full;
        var clipped = new Ds2UiRect(uv.X0, uv.Y0,
            uv.X0 + (uv.X1 - uv.X0) * fraction, uv.Y1);
        bool tiled = w.TileUv || uv.X1 - uv.X0 > 1.001f;
        r.DrawTexture(icons, vw, vh, w.Texture,
            new Ds2UiRect(rr.X0, rr.Y0, rr.X0 + width, rr.Y1), tint, clipped, tiled,
            w.Rotation);
    }

    public static void DrawText(TextRenderer text, int vw, int vh, Ds2PanelWidget w,
        Ds2UiRect box, string? raw, Vector4 color, float scale)
    {
        if (string.IsNullOrEmpty(raw)) return;
        raw = raw.Replace("\\n", "\n");
        string font = w.FontType ?? Ds2PanelRenderer.DefaultFont;
        int ts = Math.Max(1, (int)MathF.Round(scale));
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        float pad = w.Kind == Ds2PanelKind.Text ? 0f : 4f * scale;
        float maxW = MathF.Max(1f, box.Width - pad * 2f);
        bool wrap = w.Kind == Ds2PanelKind.TextBox
            || text.MeasureWidth(font, raw) * ts > maxW + 1f;
        if (wrap)
        {
            int charW = Math.Max(1, (int)(maxW / ts));
            var lines = Ds2PanelRenderer.Wrap(raw, font, charW, text);
            int gap = Math.Max(1, (int)MathF.Round(2f * scale));
            int totalH = lines.Count * lineH + Math.Max(0, lines.Count - 1) * gap;
            float y = box.Y0 + (w.CenterHeight
                ? MathF.Max(pad, (box.Height - totalH) * 0.5f) : pad);
            foreach (var line in lines)
            {
                int lw = text.MeasureWidth(font, line) * ts;
                float x = w.Justify is "center" or "justify_center"
                    ? box.X0 + (box.Width - lw) * 0.5f
                    : w.Justify is "right" or "justify_right"
                        ? box.X1 - lw - pad : box.X0 + pad;
                text.DrawString(font, vw, vh, line, (int)MathF.Round(x),
                    (int)MathF.Round(y), color, ts);
                y += lineH + gap;
            }
            return;
        }
        int tw = text.MeasureWidth(font, raw) * ts;
        float tx = w.Justify is "center" or "justify_center"
            ? box.X0 + (box.Width - tw) * 0.5f
            : w.Justify is "right" or "justify_right"
                ? box.X1 - tw - pad : box.X0 + pad;
        float ty = box.Y0 + (box.Height - lineH) * 0.5f;
        text.DrawString(font, vw, vh, raw, (int)MathF.Round(tx),
            (int)MathF.Round(ty), color, ts);
    }

    public static void DrawIconInRect(IconRenderer icons, int vw, int vh,
        GlTexture? tex, Ds2UiRect rect, float insetPx = 0f, Vector4? tint = null)
    {
        if (tex is null) return;
        int x = (int)MathF.Round(rect.X0 + insetPx);
        int y = (int)MathF.Round(rect.Y0 + insetPx);
        int w = (int)MathF.Round(rect.Width - insetPx * 2f);
        int h = (int)MathF.Round(rect.Height - insetPx * 2f);
        if (w <= 0 || h <= 0) return;
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint ?? Vector4.One);
    }
}
