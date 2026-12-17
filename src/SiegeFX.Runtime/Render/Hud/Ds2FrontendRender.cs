using System.Numerics;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2MenuScene
{
    void DrawFrontendDocument(IconRenderer icons, TextRenderer text, Ds2PanelDocument? doc,
        bool interactive, int vw, int vh)
    {
        if (doc is null || _panelRenderer is null || _frontend is null) return;
        bool richDesc = _frontend.Screen == Ds2FrontendScreen.CreateParty;
        var state = new Ds2PanelState
        {
            HoverName = interactive ? _frontend.HoverName : null,
            PressedName = interactive ? _frontend.PressedName : null,
            Visible = _frontend.IsVisible,
            Disabled = _frontend.IsDisabled,
            Text = w => richDesc && w.Name == "text_box_race_description"
                ? "" : _frontend.TextFor(w),
        };
        _panelRenderer.DrawDocument(icons, text, null, doc, vw, vh, state);
    }

    void DrawFrontendOptions(IconRenderer icons, TextRenderer text, int vw, int vh)
    {
        if (_ds2Options is null || _panelRenderer is null || _optionsPanel is not { IsOpen: true })
            return;
        _ds2Options.Draw(_panelRenderer, icons, text, vw, vh, _optionsPanel);
    }

    void DrawFrontendSubscreen(IconRenderer icons, TextRenderer text, int vw, int vh)
    {
        if (_frontend is null) return;
        var doc = _frontend.CurrentDocument;
        if (doc is null) return;
        DrawFrontendDocument(icons, text, doc, !_frontend.IsModalOpen, vw, vh);
        if (_frontend.Screen == Ds2FrontendScreen.CreateParty)
            DrawCreatePartyDescription(text, doc, _frontend, vw, vh);
        if (_frontend.IsModalOpen)
            DrawFrontendDocument(icons, text, _frontend.ModalDocument, true, vw, vh);
        var help = _frontend.ActiveHelpText;
        if (_frontend.IsModalOpen || string.IsNullOrEmpty(help)) return;
        var bar = InfoBarOf(doc);
        if (bar is null) return;
        var layout = Ds2UiLayout.ForMenu(vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(layout.Scale));
        DrawInfoBar(help, text, layout, ts, vw, vh, bar);
    }

    static Ds2UiRect? InfoBarOf(Ds2PanelDocument doc)
    {
        bool any = false;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var w in doc.Widgets)
        {
            if (!w.Visible || !w.Name.StartsWith("window_info_", StringComparison.OrdinalIgnoreCase))
                continue;
            any = true;
            x0 = MathF.Min(x0, w.Rect.X0);
            x1 = MathF.Max(x1, w.Rect.X1);
            y0 = MathF.Min(y0, w.Rect.Y0);
            y1 = MathF.Max(y1, w.Rect.Y1);
        }
        return any ? new Ds2UiRect(x0, y0, x1, y1) : null;
    }
    static void DrawCreatePartyDescription(TextRenderer text, Ds2PanelDocument doc,
        Ds2FrontendFlow flow, int vw, int vh)
    {
        var w = doc.Find("text_box_race_description");
        string raw = flow.SelectedRace?.Description ?? "";
        if (w is null || raw.Length == 0) return;
        var xf = Ds2PanelRenderer.Transform(doc, vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        var box = xf.Map(w.Rect);
        string font = w.FontType ?? Ds2PanelRenderer.DefaultFont;
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        int pad = Math.Max(2, (int)MathF.Round(4f * xf.Scale));
        int maxW = Math.Max(1, (int)MathF.Round(box.Width) - pad * 2);
        int right = (int)MathF.Round(box.X0) + pad + maxW;
        int bottom = (int)MathF.Round(box.Y1) - pad;
        int startX = (int)MathF.Round(box.X0) + pad;
        int x = startX, y = (int)MathF.Round(box.Y0) + pad;
        int spaceW = Math.Max(1, text.MeasureWidth(font, " ") * ts);
        if (spaceW <= 1) spaceW = Math.Max(1, lineH / 3);
        bool lineStart = true;
        foreach (var (word, color, spaceBefore, newline) in RichWords(raw.Replace("\\n", "\n")))
        {
            if (newline) { x = startX; y += lineH; lineStart = true; continue; }
            int ww = text.MeasureWidth(font, word) * ts;
            int pre = !lineStart && spaceBefore ? spaceW : 0;
            if (!lineStart && x + pre + ww > right) { x = startX; y += lineH; lineStart = true; pre = 0; }
            if (y + lineH > bottom + 1) break;
            text.DrawString(font, vw, vh, word, x + pre, y, color, ts);
            x += pre + ww;
            lineStart = false;
        }
    }

    static List<(string Word, Vector4 Color, bool SpaceBefore, bool Newline)> RichWords(string raw)
    {
        var outp = new List<(string, Vector4, bool, bool)>();
        var cur = new StringBuilder();
        var def = Vector4.One;
        var color = def;
        bool space = false;
        void Flush()
        {
            if (cur.Length == 0) return;
            outp.Add((cur.ToString(), color, space, false));
            cur.Clear();
            space = false;
        }
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == '<')
            {
                int close = raw.IndexOf('>', i);
                if (close < 0) { cur.Append(c); continue; }
                Flush();
                string tag = raw[(i + 1)..close].Trim();
                if (tag.StartsWith("c:", StringComparison.OrdinalIgnoreCase))
                    color = ParseColor(tag[2..], def);
                else if (tag.Equals("/c", StringComparison.OrdinalIgnoreCase))
                    color = def;
                i = close;
                continue;
            }
            if (c == '\n') { Flush(); outp.Add(("", color, false, true)); space = false; continue; }
            if (char.IsWhiteSpace(c)) { Flush(); space = true; continue; }
            cur.Append(c);
        }
        Flush();
        return outp;
    }

    static Vector4 ParseColor(string hex, Vector4 def)
    {
        hex = hex.Trim();
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex[2..];
        if (!uint.TryParse(hex, System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture, out var v)) return def;
        if (hex.Length <= 6) return new Vector4(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f,
            (v & 0xFF) / 255f, 1f);
        return new Vector4(((v >> 16) & 0xFF) / 255f, ((v >> 8) & 0xFF) / 255f,
            (v & 0xFF) / 255f, ((v >> 24) & 0xFF) / 255f);
    }

}
