using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2JournalBook { QuestBook, MapBook, LoreBook, Bestiary, Handbook }

internal enum Ds2JournalPage
{
    None, QuestSummary, QuestTasks, TaskList, PlayerStats, HandbookPage, ImagePage, MapPage
}

internal enum Ds2JournalAction
{
    None, Close, BookChanged, SelectionChanged, PageOpened, PageClosed, PageChanged
}

internal enum Ds2JournalKey
{
    Up, Down, Left, Right, Enter, Escape, Backspace, PageUp, PageDown
}

internal readonly record struct Ds2JournalResult(Ds2JournalAction Action, int Index = -1)
{
    public static readonly Ds2JournalResult None = new(Ds2JournalAction.None);
    public bool IsNone => Action == Ds2JournalAction.None;
}

internal sealed record Ds2JournalTask(string Title, string Description, bool Completed);

internal sealed record Ds2JournalQuestDetails(string DescriptionLeft, string DescriptionRight,
    string? IconTexture, IReadOnlyList<Ds2JournalTask> Tasks);

internal sealed record Ds2JournalBookEntry(string Title, string Summary,
    string DescriptionLeft, string DescriptionRight, string? IconTexture, string? ImageTexture);

/// <summary>
/// Authentic DS2 journal/quest log built from journal.gas, the five book
/// interfaces and the quest/lore pages authored under
/// /ui/interfaces/backend/journal. Sub-view state lives here; quest data is
/// read from the existing <see cref="QuestJournal"/> and lore entries can be
/// supplied by the host through <see cref="ResolveBookEntries"/>.
/// </summary>
internal sealed partial class Ds2JournalScreen
{
    bool _closeRequested;

    public Ds2JournalBook Book { get; private set; } = Ds2JournalBook.QuestBook;
    public Ds2JournalPage Page { get; private set; } = Ds2JournalPage.None;
    public string? SelectedQuestKey { get; private set; }
    public int QuestListOffset { get; private set; }
    public int LibraryOffset { get; private set; }
    public int TaskListOffset { get; private set; }
    public int StatsTab { get; private set; }
    public bool PrimaryQuests { get; private set; } = true;
    public int SelectedLibraryIndex { get; private set; } = -1;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public bool CloseRequested => _closeRequested;
    public IReadOnlyList<Ds2PanelDocument> Documents => _allDocs;

    public Func<QuestEntry, Ds2JournalQuestDetails?>? ResolveQuestDetails { get; set; }
    public Func<QuestEntry, bool>? IsSecondaryQuest { get; set; }
    public Func<QuestEntry, string?>? ResolveQuestIcon { get; set; }
    public Func<Ds2JournalBook, IReadOnlyList<Ds2JournalBookEntry>>? ResolveBookEntries { get; set; }
    public Func<int, IReadOnlyList<string>>? ResolvePlayerStats { get; set; }

    public void Open(Ds2JournalBook book = Ds2JournalBook.QuestBook)
    {
        Book = book;
        Page = Ds2JournalPage.None;
        QuestListOffset = 0;
        LibraryOffset = 0;
        TaskListOffset = 0;
        StatsTab = 0;
        PrimaryQuests = true;
        SelectedLibraryIndex = -1;
        HoverName = PressedName = null;
        _closeRequested = false;
    }

    public void ShowPage(Ds2JournalPage page) => Page = page;

    public bool ConsumeCloseRequest()
    {
        bool r = _closeRequested;
        _closeRequested = false;
        return r;
    }
}
