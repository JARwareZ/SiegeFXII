using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2MenuScene
{
    public void Draw(BarRenderer bars, TextRenderer text, IconRenderer icons, int vw, int vh, float dt)
    {
        _controller.Tick(dt);
        var layout = Ds2UiLayout.ForMenu(vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(layout.Scale));
        _scene3d?.Draw(vw, vh, dt);
        text.BeginPass();
        if (_scene3d is null)
        {
            bars.DrawRect(vw, vh, 0, 0, vw, vh, new Vector4(0.02f, 0.01f, 0.01f, 1f));
            if (Tex(BackdropTexture) is { } bg)
                icons.DrawIcon(vw, vh, bg, 0, 0, vw, vh, White);
        }
        var screen = ActiveScreen;
        foreach (var w in _doc.Widgets)
        {
            if (screen is not (Ds2FrontendScreen.MainMenu or Ds2FrontendScreen.About
                or Ds2FrontendScreen.Options)) break;
            if (!Ds2MenuController.IsVisible(w)) continue;
            if (w.Texture is not null && w.Kind is Ds2UiWidgetKind.Button or Ds2UiWidgetKind.Window
                    or Ds2UiWidgetKind.ObjectView or Ds2UiWidgetKind.Other)
            {
                var texName = w.Texture;
                if (w.Kind == Ds2UiWidgetKind.Button)
                {
                    if (_controller.IsPressed(w.Name) && w.DownTexture is not null) texName = w.DownTexture;
                    else if (_controller.IsActive(w.Name) && w.HoverTexture is not null) texName = w.HoverTexture;
                }
                var tex = Tex(texName);
                if (tex is null) continue;
                var r = layout.Map(w);
                int rw = (int)MathF.Round(r.Width), rh = (int)MathF.Round(r.Height);
                if (rw <= 0 || rh <= 0) continue;
                var uv = Ds2UiUv.ToVisualTopDown(w.Uv ?? Ds2UiUv.Full);
                icons.DrawIcon(vw, vh, tex, (int)MathF.Round(r.X0), (int)MathF.Round(r.Y0),
                    rw, rh, White, uv.X0, uv.Y0, uv.X1, uv.Y1);
            }
            else if ((w.Kind is Ds2UiWidgetKind.Text or Ds2UiWidgetKind.TextBox)
                     && !string.IsNullOrEmpty(w.Text))
                DrawWidgetText(w, text, layout, ts, vw, vh);
        }
        if (screen == Ds2FrontendScreen.MainMenu)
        {
            var msg = _controller.Notice ?? _controller.ActiveHelpText;
            if (!string.IsNullOrEmpty(msg)) DrawInfoBar(msg, text, layout, ts, vw, vh);
        }
        else if (screen == Ds2FrontendScreen.About)
        {
            DrawFrontendDocument(icons, text, _frontend?.CurrentDocument, true, vw, vh);
        }
        else if (screen == Ds2FrontendScreen.Options)
        {
            DrawFrontendOptions(icons, text, vw, vh);
        }
        else
        {
            DrawFrontendSubscreen(icons, text, vw, vh);
        }
        text.EndPass();
    }

    void DrawWidgetText(Ds2UiWidget w, TextRenderer text, Ds2UiLayout layout, int ts, int vw, int vh)
    {
        var box = layout.Map(w.ParentButtonRect ?? w.Rect);
        string fk = w.FontType ?? DefaultFont;
        string raw = w.Text!;
        int lineH = text.LineHeightOf(fk) * ts;
        if (w.Kind == Ds2UiWidgetKind.TextBox || text.MeasureWidth(fk, raw) * ts > box.Width)
        {
            float wrapW = box.Width;
            if (w.MaxWidth > 0) wrapW = MathF.Min(wrapW, w.MaxWidth * layout.Scale);
            int maxW = Math.Max(1, (int)((wrapW - 6f * layout.Scale) / ts));
            var lines = Wrap(raw, fk, maxW, text);
            float y = box.Y0 + 2f * layout.Scale;
            foreach (var line in lines)
            {
                int lw = text.MeasureWidth(fk, line) * ts;
                float x = w.Justify == "center" ? box.X0 + (box.Width - lw) * 0.5f
                    : w.Justify == "right" ? box.X1 - lw : box.X0;
                text.DrawString(fk, vw, vh, line, (int)MathF.Round(x), (int)MathF.Round(y), White, ts);
                y += lineH + 2f * layout.Scale;
            }
            return;
        }
        int tw = text.MeasureWidth(fk, raw) * ts;
        float tx = w.Justify == "center" ? box.X0 + (box.Width - tw) * 0.5f
            : w.Justify == "right" ? box.X1 - tw : box.X0;
        float ty = box.Y0 + (box.Height - lineH) * 0.5f;
        text.DrawString(fk, vw, vh, raw, (int)MathF.Round(tx), (int)MathF.Round(ty), White, ts);
    }

    void DrawInfoBar(string message, TextRenderer text, Ds2UiLayout layout, int ts, int vw, int vh,
        Ds2UiRect? rect = null)
    {
        var bar = layout.Map(rect ?? _infoBar);
        int maxW = Math.Max(1, (int)((bar.Width - 16f * layout.Scale) / ts));
        var lines = Wrap(message, InfoFont, maxW, text);
        int lineH = text.LineHeightOf(InfoFont) * ts;
        float totalH = lines.Count * lineH + (lines.Count - 1) * 2f * layout.Scale;
        float y = bar.Y0 + (bar.Height - totalH) * 0.5f;
        foreach (var line in lines)
        {
            int lw = text.MeasureWidth(InfoFont, line) * ts;
            text.DrawString(InfoFont, vw, vh, line,
                (int)MathF.Round(bar.X0 + (bar.Width - lw) * 0.5f),
                (int)MathF.Round(y), White, ts);
            y += lineH + 2f * layout.Scale;
        }
    }

    static List<string> Wrap(string text, string fontKey, int maxWidth, TextRenderer renderer)
    {
        var lines = new List<string>();
        foreach (var paragraph in text.Split('\n'))
        {
            var current = new System.Text.StringBuilder();
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && renderer.MeasureWidth(fontKey, candidate) > maxWidth)
                {
                    lines.Add(current.ToString());
                    current.Clear();
                }
                if (current.Length > 0) current.Append(' ');
                current.Append(word);
            }
            lines.Add(current.ToString());
        }
        return lines;
    }
}
