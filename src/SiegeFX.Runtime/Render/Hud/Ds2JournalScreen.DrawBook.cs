using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    static int SlotOf(string name, string prefix, int from, int to)
    {
        int n = ParseSlot(name, prefix);
        return n >= from && n <= to ? n : -1;
    }

    void DrawLibraryBook(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh)
    {
        var list = LibraryEntries();
        EnsureLibrarySelection(list);
        var selected = SelectedLibraryEntry();
        var doc = BookDoc(Book);
        int totalPages = Math.Max(1, (list.Count - 1) / 5 + 1);
        int leftPage = LibraryOffset / 5 + 1;
        bool showRight = LibraryOffset + 5 < list.Count;
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                string n = w.Name;
                int row = SlotOf(n, "entry_button_", 0, 9);
                if (row < 0) row = SlotOf(n, "entry_icon_", 0, 9);
                if (row < 0) row = SlotOf(n, "entry_text_", 0, 9);
                if (row < 0) row = SlotOf(n, "entry_frame_", 0, 9);
                if (row < 0) row = SlotOf(n, "entry_check_", 0, 9);
                if (row < 0) row = SlotOf(n, "entry_x_", 0, 9);
                if (row >= 0)
                {
                    int index = LibraryOffset + row;
                    bool populated = index < list.Count;
                    if (n.StartsWith("entry_button_", StringComparison.Ordinal))
                        return populated && index == SelectedLibraryIndex;
                    if (n.StartsWith("entry_icon_", StringComparison.Ordinal))
                        return populated && !string.IsNullOrWhiteSpace(list[index].IconTexture);
                    if (n.StartsWith("entry_check_", StringComparison.Ordinal)
                        || n.StartsWith("entry_x_", StringComparison.Ordinal)) return false;
                    return populated;
                }
                if (n is "entry_summary_text" or "entry_title_text") return selected is not null;
                if (n == "details_button") return selected is not null;
                if (n == "page_right_text") return showRight;
                return true;
            },
            Disabled = w =>
                (w.Name == "button_page_left" && LibraryOffset <= 0)
                || (w.Name == "button_page_right" && LibraryOffset + 10 >= list.Count)
                || (w.Name == "details_button" && selected is null),
            Texture = w =>
            {
                string n = w.Name;
                int row = SlotOf(n, "entry_icon_", 0, 9);
                if (row >= 0 && LibraryOffset + row < list.Count)
                    return list[LibraryOffset + row].IconTexture;
                row = SlotOf(n, "entry_frame_", 0, 9);
                if (row >= 0 && LibraryOffset + row < list.Count)
                    return LibraryOffset + row == SelectedLibraryIndex
                        ? "b_gui_ig_m_journal_frame-over"
                        : "b_gui_ig_m_journal_frame-empty";
                return null;
            },
            Text = w =>
            {
                string n = w.Name;
                int row = SlotOf(n, "entry_text_", 0, 9);
                if (row >= 0)
                    return LibraryOffset + row < list.Count
                        ? list[LibraryOffset + row].Title : "";
                if (n == "entry_title_text") return selected?.Title;
                if (n == "page_left_text")
                    return $"Page {leftPage} of {totalPages}";
                if (n == "page_right_text")
                    return $"Page {leftPage + 1} of {totalPages}";
                return null;
            },
        };
        r.DrawDocument(icons, text, null, doc, vw, vh, state);
        if (selected is not null)
            DrawClippedText(text, doc, "entry_summary_text", selected.Summary, vw, vh);
    }
}
