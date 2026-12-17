using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    static List<QuestEntry> BuildEntries(QuestJournal journal)
    {
        var list = new List<QuestEntry>();
        foreach (var e in journal.Entries)
            if (e.State == QuestState.Active) list.Add(e);
        foreach (var e in journal.Entries)
            if (e.State == QuestState.Completed || e.State == QuestState.Failed) list.Add(e);
        return list;
    }

    List<QuestEntry> VisibleEntries(QuestJournal journal)
    {
        var all = BuildEntries(journal);
        bool secondary = !PrimaryQuests;
        if (IsSecondaryQuest is null)
            return secondary ? new List<QuestEntry>() : all;
        return all.Where(e => IsSecondaryQuest(e) == secondary).ToList();
    }

    void EnsureQuestSelection(List<QuestEntry> entries)
    {
        if (entries.Count == 0) { SelectedQuestKey = null; return; }
        foreach (var e in entries)
            if (string.Equals(e.Key, SelectedQuestKey, StringComparison.OrdinalIgnoreCase))
                return;
        SelectedQuestKey = entries[0].Key;
    }

    QuestEntry? SelectedEntry(List<QuestEntry> entries)
    {
        foreach (var e in entries)
            if (string.Equals(e.Key, SelectedQuestKey, StringComparison.OrdinalIgnoreCase))
                return e;
        return null;
    }

    void ClampQuestOffset(List<QuestEntry> entries)
    {
        int max = entries.Count <= 10 ? 0 : ((entries.Count - 1) / 10) * 10;
        QuestListOffset = Math.Clamp(QuestListOffset, 0, max);
    }

    (int TotalPages, int LeftPage, int RightPage, bool ShowRight) QuestPages(List<QuestEntry> entries)
    {
        int total = Math.Max(1, (entries.Count - 1) / 5 + 1);
        int left = QuestListOffset / 5 + 1;
        bool showRight = QuestListOffset + 5 < entries.Count;
        return (total, left, left + 1, showRight);
    }

    Ds2JournalQuestDetails DetailsFor(QuestEntry entry)
    {
        if (ResolveQuestDetails?.Invoke(entry) is { } custom) return custom;
        var def = entry.Definition;
        string objective = def?.ObjectiveText is { Length: > 0 } ot ? ot : Pretty(entry.Key);
        string? progress = ProgressLine(entry);
        string left = progress is null ? objective : objective + "\n" + progress;
        string right = entry.DialogueLog.Count > 0
            ? string.Join("\n\n", entry.DialogueLog) : "";
        string title = def?.ScreenName is { Length: > 0 } sn ? sn : Pretty(entry.Key);
        var tasks = new List<Ds2JournalTask>
        {
            new(title, left, entry.State == QuestState.Completed),
        };
        return new Ds2JournalQuestDetails(left, right, ResolveQuestIcon?.Invoke(entry), tasks);
    }

    static string? ProgressLine(QuestEntry e)
    {
        var d = e.Definition;
        if (d is null) return null;
        if (d.KillCountGoal > 0) return $"({e.KillProgress} / {d.KillCountGoal})";
        if (d.TalkCountGoal > 0) return $"({e.TalkProgress} / {d.TalkCountGoal})";
        if (d.PickupCountGoal > 0) return $"({e.PickupProgress} / {d.PickupCountGoal})";
        return null;
    }

    static string Pretty(string key)
    {
        string s = key;
        if (s.StartsWith("quest_", StringComparison.OrdinalIgnoreCase)) s = s[6..];
        s = s.Replace('_', ' ').Trim();
        if (s.Length == 0) return key;
        var chars = s.ToCharArray();
        bool start = true;
        for (int i = 0; i < chars.Length; i++)
        {
            if (start && char.IsLetter(chars[i]))
            {
                chars[i] = char.ToUpperInvariant(chars[i]);
                start = false;
            }
            else if (chars[i] == ' ') start = true;
        }
        return new string(chars);
    }

    IReadOnlyList<Ds2JournalBookEntry> LibraryEntries() =>
        ResolveBookEntries?.Invoke(Book) ?? Array.Empty<Ds2JournalBookEntry>();

    Ds2JournalBookEntry? SelectedLibraryEntry()
    {
        var list = LibraryEntries();
        return SelectedLibraryIndex >= 0 && SelectedLibraryIndex < list.Count
            ? list[SelectedLibraryIndex] : null;
    }

    void EnsureLibrarySelection(IReadOnlyList<Ds2JournalBookEntry> list)
    {
        if (list.Count == 0) { SelectedLibraryIndex = -1; LibraryOffset = 0; return; }
        int maxOffset = list.Count <= 10 ? 0 : ((list.Count - 1) / 10) * 10;
        LibraryOffset = Math.Clamp(LibraryOffset, 0, maxOffset);
        if (SelectedLibraryIndex < 0 || SelectedLibraryIndex >= list.Count)
            SelectedLibraryIndex = LibraryOffset;
    }

    QuestEntry? SelectedQuestForPage(QuestJournal journal)
    {
        var entries = VisibleEntries(journal);
        EnsureQuestSelection(entries);
        return SelectedEntry(entries);
    }

}
