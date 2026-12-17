using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2DialogueScreen
{
    static readonly Vector4 White = Vector4.One;
    static readonly Vector4 InactiveInk = new(1f, 1f, 1f, 0x88 / 255f);

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        Ds2DialogueState state)
    {
        if (icons is not null)
            r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
                new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.35f));
        ApplyState(r, icons, text, vw, vh, state);
        DrawBody(r, text, vw, vh, state);
        DrawPortraits(r, icons, vw, vh, state);
        DrawReplies(r, icons, text, vw, vh, state);
    }

    void ApplyState(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, Ds2DialogueState state)
    {
        bool hasChoices = state.Replies.Count > 0;
        var panelState = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                if (w.Name == "text_box_speaker") return false;
                if (w.Name == "button_more") return state.ShowMore;
                if (w.Name == "button_end") return state.ShowEnd;
                if (w.Name == "button_replay") return state.ShowReplay;
                if (w.Name == "button_stop") return state.ShowStop;
                if (w.Name is "button_options_bg" or "button_options") return state.ShowOptions;
                if (w.Name == "window_disable_listbox") return !hasChoices;
                if (w.Name == "window_disable_portrait")
                    return !hasChoices || state.ReplyPortraitTexture is null;
                if (w.HasGroup("dialogue_choices")) return hasChoices;
                return true;
            },
            Checked = w => w.Name == "radio_button_soundoff" && state.SoundOff,
            Text = w => w.Name == "text_speaker_name" ? state.SpeakerName : null,
        };
        r.DrawDocument(icons, text, null, _doc, vw, vh, panelState);
    }

    void DrawBody(Ds2PanelRenderer r, TextRenderer? text, int vw, int vh, Ds2DialogueState state)
    {
        var widget = _doc.Find("text_box_speaker");
        if (widget is null || text is null) return;
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        var box = xf.Map(widget.Rect);
        string font = widget.FontType ?? Ds2PanelRenderer.DefaultFont;
        int lineH = Math.Max(1, text.LineHeightOf(font)) * ts;
        int gap = Math.Max(1, (int)MathF.Round(2f * xf.Scale));
        int pad = Math.Max(2, (int)MathF.Round(4f * xf.Scale));
        int maxW = Math.Max(1, (int)MathF.Round(box.Width) - pad * 2);
        string raw = (state.Body ?? "").Replace("\\n", "\n");
        var lines = Ds2PanelRenderer.Wrap(raw, font, Math.Max(1, maxW / ts), text);
        int maxH = Math.Max(1, (int)MathF.Round(box.Height) - pad * 2);
        int visible = Math.Max(1, (maxH + gap) / (lineH + gap));
        int maxScroll = Math.Max(0, lines.Count - visible);
        _textScroll = Math.Clamp(_textScroll, 0, maxScroll);
        TextScroll = _textScroll;
        int x = (int)MathF.Round(box.X0) + pad;
        int y = (int)MathF.Round(box.Y0) + pad;
        for (int i = 0; i < visible && _textScroll + i < lines.Count; i++)
            text.DrawString(font, vw, vh, lines[_textScroll + i], x,
                y + i * (lineH + gap), White, ts);
    }

    void DrawPortraits(Ds2PanelRenderer r, IconRenderer? icons, int vw, int vh,
        Ds2DialogueState state)
    {
        if (icons is null) return;
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        var main = _doc.Find("window_portrait");
        if (main is not null && !string.IsNullOrWhiteSpace(state.PortraitTexture))
            r.DrawTexture(icons, vw, vh, state.PortraitTexture, xf.Map(main.Rect), White, main.Uv);
        var reply = _doc.Find("window_portrait_reply");
        if (reply is not null && state.Replies.Count > 0
            && !string.IsNullOrWhiteSpace(state.ReplyPortraitTexture))
            r.DrawTexture(icons, vw, vh, state.ReplyPortraitTexture, xf.Map(reply.Rect),
                White, reply.Uv);
    }

    void DrawReplies(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, Ds2DialogueState state)
    {
        if (state.Replies.Count == 0) return;
        var xf = Ds2PanelRenderer.Transform(_doc, vw, vh);
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        var (rect, rowH, visible) = ListMetrics(_doc, xf);
        int count = state.Replies.Count;
        if (SelectedReply < 0 || SelectedReply >= count) SelectedReply = 0;
        EnsureSelectedVisible(SelectedReply, count, visible);
        var listWidget = _doc.Find("listbox_choices");
        string font = listWidget?.FontType ?? Ds2PanelRenderer.DefaultFont;
        int lineH = text is null ? rowH : Math.Max(1, text.LineHeightOf(font)) * ts;
        int padX = Math.Max(2, (int)MathF.Round(3f * xf.Scale));
        int left = (int)MathF.Round(rect.X0);
        int width = Math.Max(1, (int)MathF.Round(rect.Width));
        int maxW = Math.Max(1, width - padX * 2);
        for (int i = 0; i < visible; i++)
        {
            int idx = _replyScroll + i;
            if (idx >= count) break;
            int rowY = (int)MathF.Round(rect.Y0) + i * rowH;
            bool selected = idx == SelectedReply;
            if (selected && icons is not null)
                r.DrawGrid(icons, vw, vh, "ui_c_selection", left, rowY, width, rowH,
                    new Vector4(1f, 1f, 1f, 0.75f), xf.Scale);
            if (text is null) continue;
            string label = state.Replies[idx] ?? "";
            if (text.MeasureWidth(font, label) * ts > maxW)
            {
                while (label.Length > 1
                    && text.MeasureWidth(font, label + "...") * ts > maxW)
                    label = label[..^1];
                label += "...";
            }
            int ty = rowY + Math.Max(0, (rowH - lineH) / 2);
            text.DrawString(font, vw, vh, label, left + padX, ty,
                selected ? White : InactiveInk, ts);
        }
    }
}
