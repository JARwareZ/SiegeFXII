using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2MenuScene
{
    void DrawFrontendDocument(IconRenderer icons, TextRenderer text, Ds2PanelDocument? doc,
        bool interactive, int vw, int vh)
    {
        if (doc is null || _panelRenderer is null || _frontend is null) return;
        var state = new Ds2PanelState
        {
            HoverName = interactive ? _frontend.HoverName : null,
            PressedName = interactive ? _frontend.PressedName : null,
            Visible = _frontend.IsVisible,
            Disabled = _frontend.IsDisabled,
            Text = _frontend.TextFor,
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
}
