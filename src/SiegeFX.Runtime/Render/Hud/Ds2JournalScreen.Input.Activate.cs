using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    Ds2JournalResult ActivatePage(string hit, QuestJournal journal)
    {
        if (hit == "back_button")
        {
            Page = Ds2JournalPage.None;
            return new Ds2JournalResult(Ds2JournalAction.PageClosed);
        }
        if (Page == Ds2JournalPage.PlayerStats)
        {
            int tab = ParseSlot(hit, "stat_tab_");
            if (tab >= 0 && tab <= 2)
            {
                StatsTab = tab;
                return new Ds2JournalResult(Ds2JournalAction.PageChanged, tab);
            }
        }
        if (Page == Ds2JournalPage.TaskList)
        {
            if (hit == "button_tasklist_prev")
            {
                TaskListOffset = Math.Max(0, TaskListOffset - 5);
                return new Ds2JournalResult(Ds2JournalAction.PageChanged);
            }
            if (hit == "button_tasklist_next"
                && TaskListOffset + 5 < SelectedTasks(journal).Count)
            {
                TaskListOffset += 5;
                return new Ds2JournalResult(Ds2JournalAction.PageChanged);
            }
        }
        return Ds2JournalResult.None;
    }

    Ds2JournalResult ActivateQuestBook(string hit, QuestJournal journal)
    {
        var entries = VisibleEntries(journal);
        EnsureQuestSelection(entries);
        ClampQuestOffset(entries);
        int slot = ParseSlot(hit, "button_quest_");
        if (slot >= 1 && slot <= 10)
        {
            int index = QuestListOffset + slot - 1;
            if (index < 0 || index >= entries.Count) return Ds2JournalResult.None;
            SelectedQuestKey = entries[index].Key;
            return new Ds2JournalResult(Ds2JournalAction.SelectionChanged, index);
        }
        if (hit == "details_button")
        {
            if (SelectedEntry(entries) is null) return Ds2JournalResult.None;
            Page = Ds2JournalPage.QuestSummary;
            TaskListOffset = 0;
            return new Ds2JournalResult(Ds2JournalAction.PageOpened, 0);
        }
        if (hit is "button_questlist_prev" or "button_questlist_arrow_prev")
        {
            QuestListOffset = Math.Max(0, QuestListOffset - 10);
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        if (hit is "button_questlist_next" or "button_questlist_arrow_next")
        {
            if (QuestListOffset + 10 < entries.Count) QuestListOffset += 10;
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        if (hit is "tab_primary_quests" or "tab_secondary_quests")
        {
            PrimaryQuests = hit == "tab_primary_quests";
            QuestListOffset = 0;
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        return Ds2JournalResult.None;
    }

    Ds2JournalResult ActivateLibrary(string hit)
    {
        var list = LibraryEntries();
        EnsureLibrarySelection(list);
        int row = ParseSlot(hit, "entry_button_");
        if (row < 0) row = ParseSlot(hit, "entry_icon_");
        if (row >= 0 && row <= 9)
        {
            int index = LibraryOffset + row;
            if (index < 0 || index >= list.Count) return Ds2JournalResult.None;
            SelectedLibraryIndex = index;
            return new Ds2JournalResult(Ds2JournalAction.SelectionChanged, index);
        }
        if (hit == "details_button")
        {
            if (SelectedLibraryEntry() is null) return Ds2JournalResult.None;
            Page = Book == Ds2JournalBook.Bestiary
                ? Ds2JournalPage.ImagePage : Ds2JournalPage.HandbookPage;
            return new Ds2JournalResult(Ds2JournalAction.PageOpened, SelectedLibraryIndex);
        }
        if (hit == "button_page_left")
        {
            LibraryOffset = Math.Max(0, LibraryOffset - 10);
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        if (hit == "button_page_right")
        {
            if (LibraryOffset + 10 < list.Count) LibraryOffset += 10;
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        return Ds2JournalResult.None;
    }
}
