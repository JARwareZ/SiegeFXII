using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2DialogueScreenTests
{
    const string DialogueGas = """
        [t:interface,n:dialogue_box]
        {
            [t:dialog_box,n:dialog_box_main_bg]
            { rect = 236,21,788,249; gi_background = ui_c_dialog_main; }
            [t:button,n:button_close]
            { rect = 764,30,780,46; texture = b_gui_el_xbox-up; }
            [t:button,n:button_more]
            { rect = 508,221,524,237; group = dialogue_more; texture = b_gui_el_down-up; }
            [t:button,n:button_end]
            { rect = 508,221,524,237; group = dialogue_end; texture = b_gui_el_down-up; }
            [t:button,n:button_replay]
            { rect = 716,221,732,237; group = dialog_sound; texture = b_gui_el_gotostart-up; }
            [t:button,n:button_stop]
            { rect = 735,221,751,237; group = dialog_sound; texture = b_gui_el_stop-up; }
            [t:checkbox,n:radio_button_soundoff]
            {
                rect = 754,221,770,237; group = dialog_sound;
                texture = b_gui_el_sound-up;
                [messages] { onlbuttonupchecked = loadtexture(b_gui_el_sound-off-up); }
            }
            [t:button,n:button_options_bg]
            { rect = 768,567,800,599; texture = b_gui_ig_m_menubtn-up; }
            [t:text,n:text_speaker_name]
            { rect = 321,48,743,67; font_type = b_gui_fnt_16p_ringbearer-gold; }
            [t:text_box,n:text_box_speaker]
            {
                rect = 259,94,755,211; font_type = b_gui_fnt_16p_village-gold;
                text = "Hello.";
                [messages] { onlbuttondown = call(OnConversationClick$()); }
            }
            [t:dialog_box,n:dialog_box_replies]
            { rect = 236,256,788,379; group = dialogue_choices; gi_background = ui_c_dialog_main; }
            [t:listbox,n:listbox_choices]
            {
                rect = 253,328,770,360; group = dialogue_choices;
                gi_background = ui_c_textbox; font_type = b_gui_fnt_16p_village-gold;
            }
            [t:window,n:window_portrait]
            { rect = 258,33,298,83; uvcoords = 0.0,0.21875,0.625,1.0; }
            [t:window,n:window_portrait_reply]
            { rect = 258,272,298,322; group = dialogue_choices; uvcoords = 0.0,0.21875,0.625,1.0; }
        }
        """;

    static Ds2PanelRenderer Renderer() => new(null!, null!);

    static Ds2DialogueScreen Screen()
    {
        var lib = Ds2PanelLibrary.FromSources(new[] { DialogueGas });
        var doc = lib.LoadText(DialogueGas, "dialogue_box.gas");
        return new Ds2DialogueScreen(path =>
            path == Ds2DialogueScreen.DialoguePath ? doc : null);
    }

    static (float X, float Y) Center(Ds2DialogueScreen screen, string name)
    {
        var xf = Ds2PanelRenderer.Transform(screen.Document, 1280, 720);
        var rect = xf.Map(screen.Document.Find(name)!.Rect);
        return ((rect.X0 + rect.X1) * 0.5f, (rect.Y0 + rect.Y1) * 0.5f);
    }

    static Ds2DialogueResult Click(Ds2DialogueScreen screen, string name,
        Ds2DialogueState state)
    {
        var r = Renderer();
        var (x, y) = Center(screen, name);
        screen.OnMouseMove(r, 1280, 720, x, y, state);
        screen.OnMouseDown(r, 1280, 720, x, y, state);
        return screen.OnMouseUp(r, 1280, 720, x, y, state);
    }

    [Fact]
    public void ParsesGasAndRoutesEveryControlToDialogueIntents()
    {
        var screen = Screen();
        var doc = screen.Document;
        Assert.Equal(14, doc.Widgets.Count);
        Assert.Equal(new Ds2UiRect(253, 328, 770, 360),
            doc.Find("listbox_choices")!.Rect);
        Assert.Equal("b_gui_el_sound-off-up",
            doc.Find("radio_button_soundoff")!.CheckedTexture);

        var state = new Ds2DialogueState { SpeakerName = "Spear", Body = "Line", ShowMore = true };
        screen.Open(state);
        Assert.Equal(Ds2DialogueAction.Close, Click(screen, "button_close", state).Action);
        Assert.Equal(Ds2DialogueAction.Advance, Click(screen, "button_more", state).Action);
        Assert.Equal(Ds2DialogueAction.Advance, Click(screen, "text_box_speaker", state).Action);

        var end = new Ds2DialogueState { ShowEnd = true };
        Assert.Equal(Ds2DialogueAction.End, Click(screen, "button_end", end).Action);
        var plain = new Ds2DialogueState { ShowReplay = true, ShowStop = true, ShowOptions = true };
        Assert.Equal(Ds2DialogueAction.Replay, Click(screen, "button_replay", plain).Action);
        Assert.Equal(Ds2DialogueAction.Stop, Click(screen, "button_stop", plain).Action);
        Assert.Equal(Ds2DialogueAction.ToggleSound,
            Click(screen, "radio_button_soundoff", plain).Action);
        Assert.Equal(Ds2DialogueAction.Options,
            Click(screen, "button_options_bg", plain).Action);
    }

    [Fact]
    public void SelectsRepliesAndHandlesKeysAndWheel()
    {
        var screen = Screen();
        var state = new Ds2DialogueState
        {
            Body = "Long speech", ShowMore = true, ShowEnd = true,
            Replies = new[] { "One", "Two", "Three", "Four" },
        };
        screen.Open(state);
        Assert.Equal(0, screen.SelectedReply);

        var xf = Ds2PanelRenderer.Transform(screen.Document, 800, 600);
        var list = xf.Map(screen.Document.Find("listbox_choices")!.Rect);
        var r = Renderer();
        float x = list.X0 + 40f, y1 = list.Y0 + 24f;
        screen.OnMouseMove(r, 800, 600, x, y1, state);
        Assert.Equal(1, screen.HoverReply);
        screen.OnMouseDown(r, 800, 600, x, y1, state);
        var result = screen.OnMouseUp(r, 800, 600, x, y1, state);
        Assert.Equal(Ds2DialogueAction.SelectReply, result.Action);
        Assert.Equal(1, result.ReplyIndex);

        Assert.Equal(Ds2DialogueAction.SelectReply,
            screen.OnKey(Ds2DialogueKey.Down, state).Action == Ds2DialogueAction.None
                ? screen.OnKey(Ds2DialogueKey.Enter, state).Action
                : Ds2DialogueAction.None);
        Assert.Equal(2, screen.SelectedReply);
        Assert.Equal(Ds2DialogueAction.Close,
            screen.OnKey(Ds2DialogueKey.Escape, state).Action);
        Assert.Equal(Ds2DialogueAction.Replay,
            screen.OnKey(Ds2DialogueKey.Replay, state).Action);
        Assert.Equal(Ds2DialogueAction.Stop,
            screen.OnKey(Ds2DialogueKey.Stop, state).Action);
        Assert.Equal(Ds2DialogueAction.ToggleSound,
            screen.OnKey(Ds2DialogueKey.Mute, state).Action);

        screen.OnWheel(3);
        Assert.Equal(3, screen.TextScroll);
        screen.OnKey(Ds2DialogueKey.PageUp, state);
        Assert.Equal(0, screen.TextScroll);
    }
}
