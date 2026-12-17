using System.Numerics;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2PanelRenderer
{
    void DrawTextWidget(Ds2PanelWidget w, TextRenderer? text, Ds2UiTransform xf,
        int vw, int vh, Vector4 tint, Ds2PanelState state, bool disabled)
    {
        if (text is null) return;
        string? raw = state.Text?.Invoke(w) ?? w.Text;
        if (string.IsNullOrEmpty(raw)) return;
        raw = raw.Replace("\\n", "\n");
        var box = xf.Map(w.ParentButtonRect ?? w.Rect);
        string font = w.FontType ?? DefaultFont;
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        var color = disabled ? tint : White * new Vector4(1f, 1f, 1f, tint.W);
        float pad = w.Kind == Ds2PanelKind.Text ? 0f : 4f * xf.Scale;
        float maxW = MathF.Max(1f, box.Width - pad * 2f);
        bool wrap = w.Kind == Ds2PanelKind.TextBox
            || text.MeasureWidth(font, raw) * ts > maxW + 1f;
        if (wrap)
        {
            int charW = Math.Max(1, (int)(maxW / ts));
            var lines = Wrap(raw, font, charW, text);
            int gap = Math.Max(1, (int)MathF.Round(2f * xf.Scale));
            int totalH = lines.Count * lineH + Math.Max(0, lines.Count - 1) * gap;
            float y = w.CenterHeight
                ? box.Y0 + MathF.Max(pad, (box.Height - totalH) * 0.5f)
                : box.Y0 + pad;
            foreach (var line in lines)
            {
                int lw = text.MeasureWidth(font, line) * ts;
                float x = w.Justify == "center" ? box.X0 + (box.Width - lw) * 0.5f
                    : w.Justify == "right" ? box.X1 - lw - pad : box.X0 + pad;
                text.DrawString(font, vw, vh, line, (int)MathF.Round(x),
                    (int)MathF.Round(y), color, ts);
                y += lineH + gap;
            }
            return;
        }
        int tw = text.MeasureWidth(font, raw) * ts;
        float tx = w.Justify == "center" ? box.X0 + (box.Width - tw) * 0.5f
            : w.Justify == "right" ? box.X1 - tw - pad : box.X0 + pad;
        float ty = box.Y0 + (box.Height - lineH) * 0.5f;
        text.DrawString(font, vw, vh, raw, (int)MathF.Round(tx),
            (int)MathF.Round(ty), color, ts);
    }

    void DrawEditText(Ds2PanelWidget w, TextRenderer? text, Ds2UiTransform xf,
        Ds2UiRect r, int vw, int vh, Vector4 tint, Ds2PanelState state)
    {
        if (text is null) return;
        string? raw = state.Text?.Invoke(w) ?? w.Text;
        if (string.IsNullOrEmpty(raw)) return;
        string font = w.FontType ?? DefaultFont;
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        int pad = Math.Max(2, (int)MathF.Round(6f * xf.Scale));
        int maxW = Math.Max(1, (int)MathF.Round(r.Width) - pad * 2);
        while (raw.Length > 1 && text.MeasureWidth(font, raw) * ts > maxW)
            raw = raw[1..];
        text.DrawString(font, vw, vh, raw, (int)MathF.Round(r.X0) + pad,
            (int)MathF.Round(r.Y0) + Math.Max(0, ((int)MathF.Round(r.Height) - lineH) / 2),
            White * new Vector4(1f, 1f, 1f, tint.W), ts);
    }

    public static List<string> Wrap(string raw, string fontKey, int maxWidth, TextRenderer text)
    {
        var lines = new List<string>();
        int maxW = Math.Max(1, maxWidth);
        foreach (var paragraph in raw.Replace("\r", "").Split('\n'))
        {
            var cur = new StringBuilder();
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = cur.Length == 0 ? word : cur + " " + word;
                if (cur.Length > 0 && text.MeasureWidth(fontKey, candidate) > maxW)
                {
                    lines.Add(cur.ToString());
                    cur.Clear();
                }
                if (cur.Length > 0) cur.Append(' ');
                cur.Append(word);
            }
            lines.Add(cur.ToString());
        }
        return lines;
    }
}
