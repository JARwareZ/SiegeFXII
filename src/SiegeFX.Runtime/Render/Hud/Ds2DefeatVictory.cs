using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Authentic DS2 defeat/victory/respawn overlays: defeat_menu.gas, defeat_dialog.gas,
/// end_game.gas and multiplayer_respawn.gas, using their plates, buttons and fonts.
/// </summary>
internal sealed class Ds2DefeatVictory
{
    const string DefeatQuestion = "Do you want to load a saved game?";
    readonly Ds2PanelDocument _defeatMenu, _defeatDialog, _endGame, _respawn;
    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _defeatMenu; yield return _defeatDialog;
            yield return _endGame; yield return _respawn;
        }
    }

    public Ds2DefeatVictory(Ds2PanelRenderer renderer)
    {
        _defeatMenu = renderer.Load("/ui/interfaces/backend/defeat_menu/defeat_menu.gas")
            ?? new Ds2PanelDocument { AuthoredWidth = 640, AuthoredHeight = 480 };
        _defeatDialog = WithSize(renderer.Load("/ui/interfaces/backend/defeat_dialog/defeat_dialog.gas"), 640, 480);
        _endGame = renderer.Load("/ui/interfaces/backend/end_game/end_game.gas") ?? new Ds2PanelDocument();
        _respawn = WithSize(renderer.Load("/ui/interfaces/backend/multiplayer_respawn/multiplayer_respawn.gas"), 640, 480);
        Console.WriteLine($"[ds2-ui] overlays: defeat_menu={_defeatMenu.Widgets.Count} " +
                          $"defeat_dialog={_defeatDialog.Widgets.Count} end_game={_endGame.Widgets.Count} " +
                          $"respawn={_respawn.Widgets.Count} widgets");
    }

    static Ds2PanelDocument WithSize(Ds2PanelDocument? doc, float w, float h) => doc is null
        ? new Ds2PanelDocument { AuthoredWidth = w, AuthoredHeight = h }
        : new Ds2PanelDocument { Name = doc.Name, AuthoredWidth = w, AuthoredHeight = h,
            Centered = doc.Centered, Widgets = doc.Widgets };

    static string WidgetFor(string id) => id switch
    {
        "yes" => "button_yes", "no" => "button_no", "help" => "button_help",
        "resume" => "button_resume", "ghost" => "button_respawn", "exit" => "button_exit",
        _ => "",
    };

    static string IdFor(string widget) => widget switch
    {
        "button_yes" => "yes", "button_no" => "no", "button_help" => "help",
        "button_resume" => "resume", "button_respawn" => "ghost", "button_exit" => "exit",
        _ => "",
    };

    public void DrawDefeat(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        float dimT, bool showDialog, bool multiplayer, string hoverId, string pressedId,
        List<(string Id, int X, int Y, int W, int H)> buttons)
    {
        buttons.Clear();
        if (icons is null) return;
        r.DrawTexture(icons, vw, vh, "b_gui_el_dialog_ingame",
            new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.45f * dimT));
        if (dimT <= 0.4f) return;
        var menuState = new Ds2PanelState
        {
            Visible = w => w.Visible && w.Name is not ("defeat_background" or "button_respawn" or "text_respawn"),
        };
        r.DrawDocument(icons, text, null, _defeatMenu, vw, vh, menuState);
        if (!showDialog) return;
        var dialog = multiplayer ? _respawn : _defeatDialog;
        var xf = Ds2PanelRenderer.Transform(dialog, vw, vh);
        string hover = WidgetFor(hoverId), pressed = WidgetFor(pressedId);
        var state = new Ds2PanelState
        {
            HoverName = hover, PressedName = pressed,
            Visible = w => (multiplayer || w.Name is not ("button_ok" or "button_yes_2" or "button_no_2"
                or "text_yes_2" or "text_no_2" or "backend_button_ok_text")) && w.Visible,
            Text = w => w.Name == "text_defeat_game" ? DefeatQuestion : null,
        };
        r.DrawDocument(icons, text, null, dialog, vw, vh, state);
        foreach (var w in dialog.Widgets)
        {
            if (w.Kind != Ds2PanelKind.Button) continue;
            string id = IdFor(w.Name);
            if (id.Length == 0) continue;
            if (!w.Visible) continue;
            if (!multiplayer && w.Name is "button_ok" or "button_yes_2" or "button_no_2") continue;
            var rr = xf.Map(w.Rect);
            buttons.Add((id, (int)MathF.Round(rr.X0), (int)MathF.Round(rr.Y0),
                (int)MathF.Round(rr.Width), (int)MathF.Round(rr.Height)));
        }
    }

    public void DrawVictory(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        float dimT, out (int x, int y, int w, int h) okRect, out (int x, int y, int w, int h) xRect)
    {
        okRect = xRect = default;
        if (icons is null) return;
        r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
            new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.45f * dimT));
        if (dimT < 1f) return;
        r.DrawDocument(icons, text, null, _endGame, vw, vh, new Ds2PanelState());
        var xf = Ds2PanelRenderer.Transform(_endGame, vw, vh);
        foreach (var w in _endGame.Widgets)
        {
            if (w.Name == "button_eg_close")
            {
                var rr = xf.Map(w.Rect);
                okRect = ((int)MathF.Round(rr.X0), (int)MathF.Round(rr.Y0),
                    (int)MathF.Round(rr.Width), (int)MathF.Round(rr.Height));
            }
            else if (w.Name == "button_eg_exit")
            {
                var rr = xf.Map(w.Rect);
                xRect = ((int)MathF.Round(rr.X0), (int)MathF.Round(rr.Y0),
                    (int)MathF.Round(rr.Width), (int)MathF.Round(rr.Height));
            }
        }
    }
}
