namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2DialogueScreen
{
    int _pressedReply = -1;
    int _replyScroll;
    int _textScroll;

    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        Ds2DialogueState state)
    {
        var hit = HitWidget(r, vw, vh, px, py, state);
        HoverName = hit?.Name;
        HoverReply = hit is null ? HitReply(vw, vh, px, py, state.Replies.Count) : -1;
        if (HoverReply >= 0) SelectedReply = HoverReply;
    }

    public void OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        Ds2DialogueState state)
    {
        var hit = HitWidget(r, vw, vh, px, py, state);
        PressedName = hit?.Name;
        _pressedReply = hit is null ? HitReply(vw, vh, px, py, state.Replies.Count) : -1;
    }

    public Ds2DialogueResult OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        Ds2DialogueState state)
    {
        var hit = HitWidget(r, vw, vh, px, py, state);
        string? pressed = PressedName;
        int pressedReply = _pressedReply;
        PressedName = null;
        _pressedReply = -1;

        if (hit is not null && string.Equals(hit.Name, pressed, StringComparison.Ordinal))
        {
            return hit.Name switch
            {
                "button_close" => new Ds2DialogueResult(Ds2DialogueAction.Close),
                "button_more" => new Ds2DialogueResult(Ds2DialogueAction.Advance),
                "button_end" => new Ds2DialogueResult(Ds2DialogueAction.End),
                "button_replay" => new Ds2DialogueResult(Ds2DialogueAction.Replay),
                "button_stop" => new Ds2DialogueResult(Ds2DialogueAction.Stop),
                "radio_button_soundoff" => new Ds2DialogueResult(Ds2DialogueAction.ToggleSound),
                "button_options_bg" or "button_options" => new Ds2DialogueResult(Ds2DialogueAction.Options),
                "text_box_speaker" => new Ds2DialogueResult(Ds2DialogueAction.Advance),
                _ => Ds2DialogueResult.None,
            };
        }
        if (hit is null && pressedReply >= 0)
        {
            int reply = HitReply(vw, vh, px, py, state.Replies.Count);
            if (reply == pressedReply && reply >= 0)
            {
                SelectedReply = reply;
                return new Ds2DialogueResult(Ds2DialogueAction.SelectReply, reply);
            }
        }
        return Ds2DialogueResult.None;
    }

    public Ds2DialogueResult OnKey(Ds2DialogueKey key, Ds2DialogueState state)
    {
        switch (key)
        {
            case Ds2DialogueKey.Escape:
                return new Ds2DialogueResult(Ds2DialogueAction.Close);
            case Ds2DialogueKey.Replay:
                return state.ShowReplay ? new Ds2DialogueResult(Ds2DialogueAction.Replay)
                    : Ds2DialogueResult.None;
            case Ds2DialogueKey.Stop:
                return state.ShowStop ? new Ds2DialogueResult(Ds2DialogueAction.Stop)
                    : Ds2DialogueResult.None;
            case Ds2DialogueKey.Mute:
                return new Ds2DialogueResult(Ds2DialogueAction.ToggleSound);
            case Ds2DialogueKey.Enter:
            case Ds2DialogueKey.Space:
                if (state.Replies.Count > 0)
                {
                    int pick = Math.Clamp(SelectedReply < 0 ? 0 : SelectedReply,
                        0, state.Replies.Count - 1);
                    SelectedReply = pick;
                    return new Ds2DialogueResult(Ds2DialogueAction.SelectReply, pick);
                }
                return new Ds2DialogueResult(state.ShowEnd
                    ? Ds2DialogueAction.End : Ds2DialogueAction.Advance);
            case Ds2DialogueKey.Up:
                if (state.Replies.Count > 0)
                {
                    SelectedReply = Math.Max(0, (SelectedReply < 0 ? 0 : SelectedReply) - 1);
                    return Ds2DialogueResult.None;
                }
                TextScroll = Math.Max(0, _textScroll - 1);
                _textScroll = TextScroll;
                return Ds2DialogueResult.None;
            case Ds2DialogueKey.Down:
                if (state.Replies.Count > 0)
                {
                    SelectedReply = Math.Min(state.Replies.Count - 1,
                        (SelectedReply < 0 ? 0 : SelectedReply) + 1);
                    return Ds2DialogueResult.None;
                }
                _textScroll = _textScroll + 1;
                TextScroll = _textScroll;
                return Ds2DialogueResult.None;
            case Ds2DialogueKey.PageUp:
                TextScroll = Math.Max(0, _textScroll - 4);
                _textScroll = TextScroll;
                return Ds2DialogueResult.None;
            case Ds2DialogueKey.PageDown:
                _textScroll += 4;
                TextScroll = _textScroll;
                return Ds2DialogueResult.None;
            default:
                return Ds2DialogueResult.None;
        }
    }

    public void OnWheel(int direction)
    {
        _textScroll = Math.Max(0, _textScroll - direction);
        TextScroll = _textScroll;
    }
}
