using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    const string JournalClose = "button_journal_close";

    static int ParseSlot(string name, string prefix)
    {
        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return -1;
        return int.TryParse(name[prefix.Length..], out int n) ? n : -1;
    }

    string? HitName(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        QuestJournal journal)
    {
        var chrome = r.Hit(_journal, vw, vh, px, py,
            w => w.Name == JournalClose || BookFromTab(w.Name) is not null);
        if (chrome is not null) return chrome.Name;
        if (Page != Ds2JournalPage.None)
        {
            var pageDoc = PageDoc();
            return pageDoc is null ? null
                : r.Hit(pageDoc, vw, vh, px, py, w => IsPageAction(w.Name, journal))?.Name;
        }
        var doc = BookDoc(Book);
        return r.Hit(doc, vw, vh, px, py, w => IsBookAction(w.Name, journal))?.Name;
    }

    bool IsBookAction(string name, QuestJournal journal)
    {
        if (Book == Ds2JournalBook.QuestBook)
        {
            var entries = VisibleEntries(journal);
            int slot = ParseSlot(name, "button_quest_");
            if (slot >= 1 && slot <= 10)
                return QuestListOffset + slot - 1 < entries.Count;
            if (name == "details_button") return SelectedEntry(entries) is not null;
            if (name is "button_questlist_prev" or "button_questlist_arrow_prev")
                return QuestListOffset > 0;
            if (name is "button_questlist_next" or "button_questlist_arrow_next")
                return QuestListOffset + 10 < entries.Count;
            return name is "tab_primary_quests" or "tab_secondary_quests";
        }
        if (Book == Ds2JournalBook.MapBook) return false;
        var list = LibraryEntries();
        int row = ParseSlot(name, "entry_button_");
        if (row < 0) row = ParseSlot(name, "entry_icon_");
        if (row >= 0) return row <= 9 && LibraryOffset + row < list.Count;
        if (name == "details_button") return SelectedLibraryEntry() is not null;
        if (name == "button_page_left") return LibraryOffset > 0;
        if (name == "button_page_right") return LibraryOffset + 10 < list.Count;
        return false;
    }

    bool IsPageAction(string name, QuestJournal journal)
    {
        if (name == "back_button") return true;
        if (Page == Ds2JournalPage.PlayerStats)
        {
            int tab = ParseSlot(name, "stat_tab_");
            return tab >= 0 && tab <= 2;
        }
        if (Page == Ds2JournalPage.TaskList)
        {
            if (name == "button_tasklist_prev") return TaskListOffset > 0;
            if (name == "button_tasklist_next")
                return TaskListOffset + 5 < SelectedTasks(journal).Count;
        }
        return false;
    }

    IReadOnlyList<Ds2JournalTask> SelectedTasks(QuestJournal journal)
    {
        var entries = VisibleEntries(journal);
        var selected = SelectedEntry(entries);
        return selected is null
            ? Array.Empty<Ds2JournalTask>()
            : DetailsFor(selected).Tasks;
    }

    bool InsideJournal(int vw, int vh, float px, float py)
    {
        var xf = Ds2PanelRenderer.Transform(_journal, vw, vh);
        foreach (var w in _journal.Widgets)
            if (xf.Map(w.Rect).Contains(px, py)) return true;
        return false;
    }
}
