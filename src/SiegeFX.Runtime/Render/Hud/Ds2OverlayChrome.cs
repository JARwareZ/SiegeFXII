using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2OverlayHud
{
    /// <summary>rollover_help.gas hover stat card: the authored 16p ringbearer
    /// text over the common dialog_4pxtrimlight 9-slice plate (ui_c_dialog_
    /// 4pxtrimlight), clamped beside the cursor.</summary>
    public void DrawHoverCard(IconRenderer icons, TextRenderer text, int vw, int vh,
        int nearX, int nearY, List<(string Text, Vector4 Color)> lines)
    {
        if (lines.Count == 0) return;
        string font = RolloverFont;
        int ts = Math.Max(1, (int)MathF.Round(Ds2UiLayout.ForHud(vw, vh).Scale));
        int maxTextW = Math.Max(80, (int)MathF.Round(340f * ts));
        var wrapped = new List<string>();
        foreach (var (line, _) in lines)
            wrapped.AddRange(WrapLines(text, font, line, maxTextW, ts));
        if (wrapped.Count == 0) return;
        int lineH = LineHeightOf(text, font, ts);
        int contentW = 0;
        foreach (var line in wrapped) contentW = Math.Max(contentW, MeasureText(text, font, line, ts));
        int contentH = wrapped.Count * lineH;
        float pad = MathF.Max(8f, 12f * ts);
        var rect = Ds2PartyLayout.CardRect(vw, vh, contentW, contentH, pad,
            nearX + (int)MathF.Round(pad * 1.4f), nearY - contentH / 2);
        if (HasRolloverPlate)
            _r.DrawGrid(icons, vw, vh, RolloverPlate,
                (int)MathF.Round(rect.X0), (int)MathF.Round(rect.Y0),
                (int)MathF.Round(rect.Width), (int)MathF.Round(rect.Height),
                Vector4.One, ts);
        int y = (int)MathF.Round(rect.Y0 + (rect.Height - contentH) * 0.5f);
        foreach (var line in wrapped)
        {
            int lw = MeasureText(text, font, line, ts);
            int x = (int)MathF.Round(rect.X0 + (rect.Width - lw) * 0.5f);
            DrawTextLine(text, vw, vh, font, line, x, y, Vector4.One, ts);
            y += lineH;
        }
    }

    /// <summary>Bottom-center rollover education sentence on the DS2
    /// dialog_4pxtrimlight plate with the gas 16p font.</summary>
    public void DrawHelpStrip(IconRenderer icons, TextRenderer text, int vw, int vh,
        string line1, string? line2)
    {
        if (string.IsNullOrEmpty(line1)) return;
        string font = RolloverFont;
        int ts = Math.Max(1, (int)MathF.Round(Ds2UiLayout.ForHud(vw, vh).Scale));
        int maxTextW = Math.Max(80, (int)MathF.Round(vw * 0.58f));
        var wrapped = new List<string>();
        wrapped.AddRange(WrapLines(text, font, line1, maxTextW, ts));
        if (!string.IsNullOrEmpty(line2))
            wrapped.AddRange(WrapLines(text, font, line2, maxTextW, ts));
        int lineH = LineHeightOf(text, font, ts);
        int contentW = 0;
        foreach (var line in wrapped) contentW = Math.Max(contentW, MeasureText(text, font, line, ts));
        int contentH = wrapped.Count * lineH;
        float pad = MathF.Max(8f, 12f * ts);
        int w = Math.Min(vw - 8, contentW + (int)MathF.Round(pad * 2));
        int h = Math.Min(vh - 8, contentH + (int)MathF.Round(pad * 2));
        int x = (vw - w) / 2;
        int y = Math.Max(4, vh - h - 4);
        if (HasRolloverPlate)
            _r.DrawGrid(icons, vw, vh, RolloverPlate, x, y, w, h, Vector4.One, ts);
        int ty = y + (h - contentH) / 2;
        foreach (var line in wrapped)
        {
            int lw = MeasureText(text, font, line, ts);
            DrawTextLine(text, vw, vh, font, line, x + (w - lw) / 2, ty, Vector4.One, ts);
            ty += lineH;
        }
    }

    /// <summary>chapter_message.gas: authored b_gui_el_title_chapter_graphic
    /// halves + act/chapter/title text boxes (42p/32p/22p ringbearer-gold).</summary>
    public void DrawChapterMessage(IconRenderer icons, TextRenderer text,
        int vw, int vh, string chapterKey, float alpha)
    {
        if (alpha <= 0f || _chapter.Widgets.Count == 0) return;
        var xf = Ds2PanelRenderer.Transform(_chapter, vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        foreach (var w in _chapter.Widgets)
        {
            if (!w.Visible) continue;
            var r = xf.Map(w.Rect);
            if (!string.IsNullOrEmpty(w.Texture))
            {
                _r.DrawTexture(icons, vw, vh, w.Texture, r,
                    new Vector4(1f, 1f, 1f, Math.Clamp(w.Alpha * alpha, 0f, 1f)),
                    w.Uv, w.TileUv, w.Rotation);
                continue;
            }
            string? s = w.Name switch
            {
                "chapter_text" => Ds2PartyLayout.ChapterLabel(chapterKey),
                "act_text" => "",
                "title_text" => "",
                _ => w.Text,
            };
            if (string.IsNullOrEmpty(s)) continue;
            string font = w.FontType ?? ChapterFont;
            int lineH = LineHeightOf(text, font, ts);
            int lw = MeasureText(text, font, s, ts);
            int x = (int)MathF.Round(r.X0 + (r.Width - lw) * 0.5f);
            int y = (int)MathF.Round(r.Y0 + (r.Height - lineH) * 0.5f);
            DrawTextLine(text, vw, vh, font, s, x, y,
                new Vector4(1f, 1f, 1f, Math.Clamp(alpha, 0f, 1f)), ts);
        }
    }

    /// <summary>radar_overlay.gas map border pieces (b_gui_ig_m_journal_map_
    /// border) replacing the DS1 b_gui_ig_mnu_mmap_* chrome on DS2.</summary>
    public void DrawRadarOverlay(IconRenderer icons, int vw, int vh)
    {
        if (_radarOverlay.Widgets.Count == 0) return;
        var xf = Ds2PanelRenderer.Transform(_radarOverlay, vw, vh);
        foreach (var w in _radarOverlay.Widgets)
        {
            if (!w.Visible || string.IsNullOrEmpty(w.Texture)) continue;
            _r.DrawTexture(icons, vw, vh, w.Texture, xf.Map(w.Rect),
                new Vector4(1f, 1f, 1f, Math.Clamp(w.Alpha, 0f, 1f)),
                w.Uv, w.TileUv, w.Rotation);
        }
    }
}
