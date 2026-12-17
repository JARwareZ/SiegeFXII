using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    public Ds2JournalResult OnKey(Ds2JournalKey key, QuestJournal journal)
    {
        switch (key)
        {
            case Ds2JournalKey.Escape:
                if (Page != Ds2JournalPage.None)
                {
                    Page = Ds2JournalPage.None;
                    return new Ds2JournalResult(Ds2JournalAction.PageClosed);
                }
                _closeRequested = true;
                return new Ds2JournalResult(Ds2JournalAction.Close);
            case Ds2JournalKey.Backspace:
                if (Page == Ds2JournalPage.None) return Ds2JournalResult.None;
                Page = Ds2JournalPage.None;
                return new Ds2JournalResult(Ds2JournalAction.PageClosed);
            case Ds2JournalKey.Left:
            case Ds2JournalKey.Right:
                if (Page == Ds2JournalPage.PlayerStats)
                {
                    int next = Math.Clamp(StatsTab + (key == Ds2JournalKey.Right ? 1 : -1), 0, 2);
                    if (next == StatsTab) return Ds2JournalResult.None;
                    StatsTab = next;
                    return new Ds2JournalResult(Ds2JournalAction.PageChanged, next);
                }
                int count = 5;
                int book = ((int)Book + (key == Ds2JournalKey.Right ? 1 : count - 1)) % count;
                Book = (Ds2JournalBook)book;
                Page = Ds2JournalPage.None;
                QuestListOffset = LibraryOffset = TaskListOffset = 0;
                SelectedLibraryIndex = -1;
                return new Ds2JournalResult(Ds2JournalAction.BookChanged, book);
            case Ds2JournalKey.PageUp:
            case Ds2JournalKey.PageDown:
                return PageBy(key == Ds2JournalKey.PageDown ? 1 : -1, journal);
            case Ds2JournalKey.Up:
            case Ds2JournalKey.Down:
                return MoveSelection(key == Ds2JournalKey.Down ? 1 : -1, journal);
            case Ds2JournalKey.Enter:
                return Page == Ds2JournalPage.None
                    ? Activate("details_button", journal) : Ds2JournalResult.None;
            default:
                return Ds2JournalResult.None;
        }
    }

    public Ds2JournalResult OnWheel(int direction, QuestJournal journal) =>
        OnKey(direction > 0 ? Ds2JournalKey.PageDown : Ds2JournalKey.PageUp, journal);

    Ds2JournalResult PageBy(int dir, QuestJournal journal)
    {
        if (Page == Ds2JournalPage.TaskList)
        {
            int tasks = SelectedTasks(journal).Count;
            int max = tasks <= 5 ? 0 : ((tasks - 1) / 5) * 5;
            TaskListOffset = Math.Clamp(TaskListOffset + dir * 5, 0, max);
            return new Ds2JournalResult(Ds2JournalAction.PageChanged);
        }
        if (Page != Ds2JournalPage.None) return Ds2JournalResult.None;
        if (Book == Ds2JournalBook.QuestBook)
        {
            var entries = VisibleEntries(journal);
            EnsureQuestSelection(entries);
            ClampQuestOffset(entries);
            int max = entries.Count <= 10 ? 0 : ((entries.Count - 1) / 10) * 10;
            int next = Math.Clamp(QuestListOffset + dir * 10, 0, max);
            if (next == QuestListOffset) return Ds2JournalResult.None;
            QuestListOffset = next;
            return new Ds2JournalResult(Ds2JournalAction.PageChanged, next);
        }
        if (Book == Ds2JournalBook.MapBook) return Ds2JournalResult.None;
        var list = LibraryEntries();
        EnsureLibrarySelection(list);
        int maxLib = list.Count <= 10 ? 0 : ((list.Count - 1) / 10) * 10;
        int nextLib = Math.Clamp(LibraryOffset + dir * 10, 0, maxLib);
        if (nextLib == LibraryOffset) return Ds2JournalResult.None;
        LibraryOffset = nextLib;
        return new Ds2JournalResult(Ds2JournalAction.PageChanged, nextLib);
    }

    Ds2JournalResult MoveSelection(int dir, QuestJournal journal)
    {
        if (Page != Ds2JournalPage.None) return Ds2JournalResult.None;
        if (Book == Ds2JournalBook.QuestBook)
        {
            var entries = VisibleEntries(journal);
            if (entries.Count == 0) return Ds2JournalResult.None;
            EnsureQuestSelection(entries);
            int current = 0;
            for (int i = 0; i < entries.Count; i++)
                if (string.Equals(entries[i].Key, SelectedQuestKey,
                    StringComparison.OrdinalIgnoreCase)) { current = i; break; }
            int next = Math.Clamp(current + dir, 0, entries.Count - 1);
            if (next == current) return Ds2JournalResult.None;
            SelectedQuestKey = entries[next].Key;
            QuestListOffset = (next / 10) * 10;
            return new Ds2JournalResult(Ds2JournalAction.SelectionChanged, next);
        }
        if (Book == Ds2JournalBook.MapBook) return Ds2JournalResult.None;
        var list = LibraryEntries();
        if (list.Count == 0) return Ds2JournalResult.None;
        EnsureLibrarySelection(list);
        int target = Math.Clamp(SelectedLibraryIndex + dir, 0, list.Count - 1);
        if (target == SelectedLibraryIndex) return Ds2JournalResult.None;
        SelectedLibraryIndex = target;
        LibraryOffset = (target / 10) * 10;
        return new Ds2JournalResult(Ds2JournalAction.SelectionChanged, target);
    }
}
