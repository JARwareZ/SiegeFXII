using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    static readonly Vector4 White = Vector4.One;

    static string FrameTexture(QuestEntry entry) => entry.State switch
    {
        QuestState.Completed => "b_gui_ig_m_journal_frame-solved",
        QuestState.Active => "b_gui_ig_m_journal_frame-over",
        _ => "b_gui_ig_m_journal_frame-empty",
    };

    static string QuestTitle(QuestEntry entry) =>
        entry.Definition?.ScreenName is { Length: > 0 } sn ? sn : Pretty(entry.Key);

    static void DrawClippedText(TextRenderer? text, Ds2PanelDocument doc,
        string widgetName, string? value, int vw, int vh, Vector4? color = null)
    {
        if (text is null) return;
        var w = doc.Find(widgetName);
        if (w is null) return;
        var xf = Ds2PanelRenderer.Transform(doc, vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        var box = xf.Map(w.Rect);
        string font = w.FontType ?? Ds2PanelRenderer.DefaultFont;
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        int gap = Math.Max(1, (int)MathF.Round(2f * xf.Scale));
        int pad = Math.Max(1, (int)MathF.Round(4f * xf.Scale));
        int maxW = Math.Max(1, (int)MathF.Round(box.Width) - pad * 2);
        int maxH = Math.Max(1, (int)MathF.Round(box.Height) - pad * 2);
        string raw = (value ?? "").Replace("\\n", "\n");
        var lines = Ds2PanelRenderer.Wrap(raw, font, Math.Max(1, maxW / ts), text);
        int visible = Math.Max(1, (maxH + gap) / (lineH + gap));
        int top = (int)MathF.Round(box.Y0) + pad;
        var ink = color ?? White;
        for (int i = 0; i < visible && i < lines.Count; i++)
        {
            int lw = text.MeasureWidth(font, lines[i]) * ts;
            int x = w.Justify == "center"
                ? (int)MathF.Round(box.X0 + (box.Width - lw) * 0.5f)
                : w.Justify == "right"
                    ? (int)MathF.Round(box.X1) - lw - pad
                    : (int)MathF.Round(box.X0) + pad;
            text.DrawString(font, vw, vh, lines[i], x, top + i * (lineH + gap), ink, ts);
        }
    }
}
