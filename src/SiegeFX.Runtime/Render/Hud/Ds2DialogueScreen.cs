using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2DialogueAction
{
    None, Advance, End, Close, SelectReply, Replay, Stop, ToggleSound, Options
}

internal enum Ds2DialogueKey
{
    Enter, Space, Escape, Up, Down, PageUp, PageDown, Replay, Stop, Mute
}

internal readonly record struct Ds2DialogueResult(Ds2DialogueAction Action, int ReplyIndex = -1)
{
    public static readonly Ds2DialogueResult None = new(Ds2DialogueAction.None);
    public bool IsNone => Action == Ds2DialogueAction.None;
}

/// <summary>Per-frame snapshot of the existing dialogue tree node.</summary>
internal sealed class Ds2DialogueState
{
    public string SpeakerName { get; init; } = "";
    public string Body { get; init; } = "";
    public IReadOnlyList<string> Replies { get; init; } = Array.Empty<string>();
    public bool ShowMore { get; init; }
    public bool ShowEnd { get; init; }
    public bool ShowReplay { get; init; } = true;
    public bool ShowStop { get; init; } = true;
    public bool ShowOptions { get; init; } = true;
    public bool SoundOff { get; init; }
    public string? PortraitTexture { get; init; }
    public string? ReplyPortraitTexture { get; init; }
}

/// <summary>
/// Authentic DS2 dialogue box from dialogue_box.gas: dialog_main/inner
/// plates, portrait and reply portraits, speaker text box, listbox_2 reply
/// rows, close/more/end/replay/stop/sound controls and bottom-right options
/// button. Pure view: node data arrives in <see cref="Ds2DialogueState"/>
/// and input returns intents for the host's existing dialogue logic.
/// </summary>
internal sealed partial class Ds2DialogueScreen
{
    internal const string DialoguePath = "/ui/interfaces/backend/dialogue_box/dialogue_box.gas";
    readonly Ds2PanelDocument _doc;

    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public int HoverReply { get; private set; } = -1;
    public int SelectedReply { get; set; } = -1;
    public int TextScroll { get; private set; }
    public Ds2PanelDocument Document => _doc;
    public IEnumerable<Ds2PanelDocument> Documents { get { yield return _doc; } }

    public Ds2DialogueScreen(Ds2PanelRenderer renderer) : this(renderer.Load) { }

    internal Ds2DialogueScreen(Func<string, Ds2PanelDocument?> load)
    {
        _doc = load(DialoguePath)
            ?? new Ds2PanelDocument { Name = "dialogue_box.gas" };
    }

    public void Open(Ds2DialogueState state)
    {
        HoverName = PressedName = null;
        HoverReply = _pressedReply = -1;
        TextScroll = _textScroll = 0;
        _replyScroll = 0;
        SelectedReply = state.Replies.Count > 0 ? 0 : -1;
    }

    public void Update(Ds2DialogueState state)
    {
        if (state.Replies.Count == 0) { SelectedReply = -1; _replyScroll = 0; }
        else if (SelectedReply < 0 || SelectedReply >= state.Replies.Count) SelectedReply = 0;
    }

    static bool IsActionable(Ds2PanelWidget w, Ds2DialogueState state) => w.Name switch
    {
        "button_close" => true,
        "button_more" => state.ShowMore,
        "button_end" => state.ShowEnd,
        "button_replay" => state.ShowReplay,
        "button_stop" => state.ShowStop,
        "radio_button_soundoff" => true,
        "button_options_bg" or "button_options" => state.ShowOptions,
        "text_box_speaker" => true,
        _ => false,
    };

    Ds2PanelWidget? HitWidget(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        Ds2DialogueState state) =>
        r.Hit(_doc, vw, vh, px, py, w => IsActionable(w, state));

    static (Ds2UiRect Rect, int RowH, int Visible) ListMetrics(
        Ds2PanelDocument doc, Ds2UiTransform xf)
    {
        var list = doc.Find("listbox_choices");
        var rect = xf.Map(list?.Rect ?? new Ds2UiRect(253, 328, 770, 360));
        int rowH = Math.Max(1, (int)MathF.Round(16f * xf.Scale));
        int visible = Math.Max(1, (int)MathF.Round(rect.Height) / rowH);
        return (rect, rowH, visible);
    }

    int HitReply(int vw, int vh, float px, float py, int count)
    {
        if (count <= 0) return -1;
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        var (rect, rowH, visible) = ListMetrics(_doc, xf);
        if (!rect.Contains(px, py)) return -1;
        int rel = (int)(py - MathF.Round(rect.Y0));
        if (rel < 0) return -1;
        int row = rel / rowH;
        if (row < 0 || row >= visible) return -1;
        _replyScroll = Math.Clamp(_replyScroll, 0, Math.Max(0, count - visible));
        int index = _replyScroll + row;
        return index >= 0 && index < count ? index : -1;
    }

    void EnsureSelectedVisible(int selected, int count, int visible)
    {
        int max = Math.Max(0, count - visible);
        if (selected >= 0)
        {
            if (selected < _replyScroll) _replyScroll = selected;
            else if (selected >= _replyScroll + visible)
                _replyScroll = selected - visible + 1;
        }
        _replyScroll = Math.Clamp(_replyScroll, 0, max);
    }
}
