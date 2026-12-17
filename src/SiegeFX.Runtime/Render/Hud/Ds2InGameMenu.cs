using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2InGameMenuResult
{
    None, Resume, Options, SaveGame, LoadGame, ExitGame, ExitConfirmed, CancelConfirm
}

/// <summary>
/// Authentic DS2 in-game Escape menu driven by in_game_menu.gas (dialog plates
/// b_gui_el_dialog_ingame_01/02/03 and buildabtn buttons) plus backend_dialog.gas
/// for the exit confirmation and end-of-session notice.
/// </summary>
internal sealed class Ds2InGameMenu
{
    const string ConfirmText = "ARE YOU SURE YOU WANT TO EXIT TO THE MAIN MENU WITHOUT SAVING?";
    readonly Ds2PanelDocument _menu;
    readonly Ds2PanelDocument _dialog;

    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public int MenuWidgetCount => _menu.Widgets.Count;
    public int DialogWidgetCount => _dialog.Widgets.Count;
    public IEnumerable<Ds2PanelDocument> Documents
    {
        get { yield return _menu; yield return _dialog; }
    }

    public Ds2InGameMenu(Ds2PanelRenderer renderer)
    {
        _menu = renderer.Load("/ui/interfaces/backend/in_game_menu/in_game_menu.gas")
                ?? new Ds2PanelDocument { Name = "in_game_menu.gas", AuthoredWidth = 640, AuthoredHeight = 480 };
        _dialog = renderer.Load("/ui/interfaces/backend/backend_dialog/backend_dialog.gas")
                  ?? new Ds2PanelDocument { Name = "backend_dialog.gas" };
        Console.WriteLine($"[ds2-ui] in_game_menu.gas: {_menu.Widgets.Count} widgets; " +
                          $"backend_dialog.gas: {_dialog.Widgets.Count} widgets");
    }

    Ds2PanelWidget? Hit(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool confirming, bool notice, bool saveLoadDisabled)
    {
        if (confirming || notice)
        {
            Func<Ds2PanelWidget, bool> filter = w =>
            {
                if (w.Name is "dialog_button_left" or "dialog_button_right")
                    return !notice;
                if (w.Name == "dialog_button_center") return notice;
                return false;
            };
            var doc = _dialog;
            var xf = Ds2PanelRenderer.Transform(doc, vw, vh);
            foreach (var w in doc.Widgets)
                if (filter(w) && xf.Map(w.Rect).Contains(px, py)) return w;
            return null;
        }
        Func<Ds2PanelWidget, bool> menuFilter = w =>
            w.IsActionable && !(saveLoadDisabled && w.Name == "save_button");
        return r.Hit(_menu, vw, vh, px, py, menuFilter);
    }

    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool confirming, bool notice, bool saveLoadDisabled)
    {
        HoverName = Hit(r, vw, vh, px, py, confirming, notice, saveLoadDisabled)?.Name;
    }

    public void OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool confirming, bool notice, bool saveLoadDisabled)
    {
        PressedName = Hit(r, vw, vh, px, py, confirming, notice, saveLoadDisabled)?.Name;
    }

    public Ds2InGameMenuResult OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool confirming, bool notice, bool saveLoadDisabled)
    {
        var hit = Hit(r, vw, vh, px, py, confirming, notice, saveLoadDisabled)?.Name;
        var pressed = PressedName;
        PressedName = null;
        if (hit is null || !string.Equals(hit, pressed, StringComparison.Ordinal)) return Ds2InGameMenuResult.None;
        if (confirming || notice)
        {
            if (notice) return Ds2InGameMenuResult.ExitConfirmed;
            if (hit == "dialog_button_left") return Ds2InGameMenuResult.ExitConfirmed;
            if (hit == "dialog_button_right") return Ds2InGameMenuResult.CancelConfirm;
            return Ds2InGameMenuResult.None;
        }
        return hit switch
        {
            "resume_button" => Ds2InGameMenuResult.Resume,
            "options_button" => Ds2InGameMenuResult.Options,
            "save_button" => Ds2InGameMenuResult.SaveGame,
            "exit_game_button" => Ds2InGameMenuResult.ExitGame,
            _ => Ds2InGameMenuResult.None,
        };
    }

    public string? ActionText(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool confirming, bool notice, bool saveLoadDisabled) =>
        Hit(r, vw, vh, px, py, confirming, notice, saveLoadDisabled)?.Action;

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        bool confirming, bool notice, string? noticeLine1, string? noticeLine2,
        (string L1, string L2)? confirmLines, bool saveLoadDisabled)
    {
        if (icons is null) return;
        r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
            new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.55f));
        var menuState = new Ds2PanelState
        {
            HoverName = confirming || notice ? null : HoverName,
            PressedName = confirming || notice ? null : PressedName,
            Disabled = w => saveLoadDisabled && w.Name is "save_button" or "load_button",
        };
        r.DrawDocument(icons, text, null, _menu, vw, vh, menuState);
        if (!confirming && !notice) return;
        r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
            new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.40f));
        string body = notice
            ? $"{noticeLine1 ?? ""}{(string.IsNullOrEmpty(noticeLine2) ? "" : "\n" + noticeLine2)}"
            : confirmLines is { } cl ? $"{cl.L1}\n{cl.L2}" : ConfirmText;
        var dialogState = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (w.Name.StartsWith("checkbox_disable_dialog", StringComparison.Ordinal)) return false;
                if (w.Name is "text_disable_dialog") return false;
                if (w.Name is "dialog_button_left" or "dialog_button_right") return !notice;
                if (w.Name == "dialog_button_center") return notice;
                return w.Visible;
            },
            Text = w => w.Name == "dialog_text_box" ? body : null,
        };
        r.DrawDocument(icons, text, null, _dialog, vw, vh, dialogState);
    }
}
