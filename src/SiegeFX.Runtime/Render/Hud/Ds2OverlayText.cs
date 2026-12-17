using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2OverlayHud
{
    /// <summary>member_labels.gas: the authored 12p ringbearer-gold font
    /// over each visible party member's head. The GAS has no plate, so only
    /// the DS2 font ink is drawn.</summary>
    public void DrawMemberLabel(IconRenderer? icons, TextRenderer text, int vw, int vh,
        int cx, int y, string label, float alpha)
    {
        if (string.IsNullOrEmpty(label) || alpha <= 0f) return;
        string font = MemberLabelFontType;
        int ts = Math.Max(1, (int)MathF.Round(Ds2UiLayout.ForHud(vw, vh).Scale));
        int w = MeasureText(text, font, label, ts);
        DrawTextLine(text, vw, vh, font, label, cx - w / 2, y,
            new Vector4(1f, 1f, 1f, alpha), ts);
    }

    /// <summary>generic_text.gas: authored 22p ringbearer-gold notification
    /// text placed in the upper third of the screen (skrit fPercent=0.33).</summary>
    public void DrawNotification(IconRenderer? icons, TextRenderer text, int vw, int vh,
        string body, float alpha)
    {
        if (string.IsNullOrWhiteSpace(body) || alpha <= 0f) return;
        DrawNotificationBlock(icons, text, vw, vh, new[] { (body, alpha) });
    }

    public void DrawSaveToast(IconRenderer? icons, TextRenderer text, int vw, int vh,
        string body, float alpha) => DrawNotification(icons, text, vw, vh, body, alpha);

    /// <summary>Stacked generic_text.gas notifications (the DS2 message strip
    /// replacement): centered in the upper third, wrapped to viewport width.</summary>
    public void DrawMessages(IconRenderer? icons, TextRenderer text, int vw, int vh,
        IReadOnlyList<(string Text, float Alpha)> messages)
    {
        if (messages.Count == 0) return;
        DrawNotificationBlock(icons, text, vw, vh, messages);
    }

    void DrawNotificationBlock(IconRenderer? icons, TextRenderer text, int vw, int vh,
        IReadOnlyList<(string Text, float Alpha)> messages)
    {
        string font = MessageFontType;
        int ts = Math.Max(1, (int)MathF.Round(Ds2UiLayout.ForHud(vw, vh).Scale));
        int maxW = Math.Max(1, (int)MathF.Round(vw * 0.62f));
        int lineH = LineHeightOf(text, font, ts);
        var lines = new List<(string Text, float Alpha)>();
        foreach (var (raw, alpha) in messages)
            foreach (var line in WrapLines(text, font, raw, maxW, ts))
                lines.Add((line, alpha));
        if (lines.Count == 0) return;
        int totalH = lines.Count * lineH;
        int y = (int)MathF.Round(vh * 0.33f) - totalH / 2;
        foreach (var (line, alpha) in lines)
        {
            int w = MeasureText(text, font, line, ts);
            DrawTextLine(text, vw, vh, font, line, (vw - w) / 2, y,
                new Vector4(1f, 1f, 1f, Math.Clamp(alpha, 0f, 1f)), ts);
            y += lineH;
        }
    }

    /// <summary>Compact quest readout using DS2 16p/12p ringbearer-gold ink,
    /// placed right of the party column so it never overlaps the DS2 AWP.</summary>
    public void DrawQuestTracker(TextRenderer text, int vw, int vh,
        string title, string objective)
    {
        var layout = Ds2UiLayout.ForHud(vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(layout.Scale));
        int x = (int)MathF.Round(220f * layout.Scale);
        int y = (int)MathF.Round(110f * layout.Scale);
        if (!string.IsNullOrEmpty(title))
            DrawTextLine(text, vw, vh, RolloverFont, title, x, y, Vector4.One, ts);
        if (!string.IsNullOrEmpty(objective))
            DrawTextLine(text, vw, vh, BodyFont, objective, x,
                y + LineHeightOf(text, RolloverFont, ts), Vector4.One, ts);
    }

    /// <summary>Chat-history scrollback on the DS2 trimlight plate with
    /// ringbearer-gold text instead of the DS1 translucent band.</summary>
    public void DrawMessageHistory(IconRenderer? icons, TextRenderer text,
        int vw, int vh, string title, IReadOnlyList<string> rows)
    {
        if (icons is null || rows.Count == 0) return;
        int ts = Math.Max(1, (int)MathF.Round(Ds2UiLayout.ForHud(vw, vh).Scale));
        int lineH = LineHeightOf(text, BodyFont, ts);
        int headerH = LineHeightOf(text, RolloverFont, ts);
        int panelW = Math.Max(1, (int)MathF.Round(vw * 0.655f));
        int panelH = headerH + rows.Count * lineH + 12 * ts;
        int px = (vw - panelW) / 2;
        int py = Math.Max(4, (int)MathF.Round(30f * ts));
        if (HasRolloverPlate)
            _r.DrawGrid(icons, vw, vh, RolloverPlate, px, py, panelW, panelH, Vector4.One, ts);
        int padX = Math.Max(4, 8 * ts);
        int y = py + 5 * ts;
        DrawTextLine(text, vw, vh, RolloverFont, title, px + padX, y, Vector4.One, ts);
        y += headerH;
        foreach (var row in rows)
        {
            DrawTextLine(text, vw, vh, BodyFont, row, px + padX, y, Vector4.One, ts);
            y += lineH;
        }
    }

    internal static List<string> WrapLines(TextRenderer text, string font,
        string raw, int maxWidth, int ts)
    {
        var lines = new List<string>();
        int maxW = Math.Max(1, maxWidth);
        foreach (var paragraph in raw.Replace("\r", "").Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                lines.Add("");
                continue;
            }
            var cur = words[0];
            for (int i = 1; i < words.Length; i++)
            {
                var candidate = cur + " " + words[i];
                if (MeasureText(text, font, candidate, ts) > maxW)
                {
                    lines.Add(cur);
                    cur = words[i];
                }
                else cur = candidate;
            }
            lines.Add(cur);
        }
        return lines;
    }
}
