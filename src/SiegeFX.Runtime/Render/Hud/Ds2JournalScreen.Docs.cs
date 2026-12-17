using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    readonly Ds2PanelDocument _journal, _questbook, _handbook, _bestiary, _lorebook,
        _mapbook, _statbook, _pageQuestSummary, _pageQuestTasks, _pageTaskList,
        _pagePlayerStats, _pageImage, _pageMap;
    readonly List<Ds2PanelDocument> _handbookPages = new();
    readonly IReadOnlyList<Ds2PanelDocument> _allDocs;
    const string JournalPath = "/ui/interfaces/backend/journal/journal.gas";
    const string QuestBookPath =
        "/ui/interfaces/backend/journal/books/questbook/questbook.gas";
    const string HandbookPath =
        "/ui/interfaces/backend/journal/books/handbook/handbook.gas";
    const string BestiaryPath =
        "/ui/interfaces/backend/journal/books/bestiary/bestiary.gas";
    const string LoreBookPath =
        "/ui/interfaces/backend/journal/books/lorebook/lorebook.gas";
    const string MapBookPath =
        "/ui/interfaces/backend/journal/books/mapbook/mapbook.gas";
    const string StatBookPath =
        "/ui/interfaces/backend/journal/books/statbook/statbook.gas";
    const string PageBase = "/ui/interfaces/backend/journal/pages/";

    public Ds2JournalScreen(Ds2PanelRenderer renderer) : this(renderer.Load) { }

    internal Ds2JournalScreen(Func<string, Ds2PanelDocument?> load)
    {
        _journal = LoadDoc(load, JournalPath, "journal.gas");
        _questbook = LoadDoc(load, QuestBookPath, "questbook.gas");
        _handbook = LoadDoc(load, HandbookPath, "handbook.gas");
        _bestiary = LoadDoc(load, BestiaryPath, "bestiary.gas");
        _lorebook = LoadDoc(load, LoreBookPath, "lorebook.gas");
        _mapbook = LoadDoc(load, MapBookPath, "mapbook.gas");
        _statbook = LoadDoc(load, StatBookPath, "statbook.gas");
        _pageQuestSummary = LoadPage(load, "page_questsummary");
        _pageQuestTasks = LoadPage(load, "page_questtasks");
        _pageTaskList = LoadPage(load, "page_tasklist");
        _pagePlayerStats = LoadPage(load, "page_playerstats");
        _pageImage = LoadPage(load, "page_image");
        _pageMap = LoadPage(load, "page_map");
        for (int i = 1; i <= 5; i++)
            _handbookPages.Add(LoadPage(load, $"page_handbook_{i}"));
        var docs = new List<Ds2PanelDocument>
        {
            _journal, _questbook, _handbook, _bestiary, _lorebook, _mapbook,
            _statbook, _pageQuestSummary, _pageQuestTasks, _pageTaskList,
            _pagePlayerStats, _pageImage, _pageMap,
        };
        docs.AddRange(_handbookPages);
        _allDocs = docs;
    }

    static Ds2PanelDocument LoadPage(Func<string, Ds2PanelDocument?> load, string name) =>
        LoadDoc(load, $"{PageBase}{name}/{name}.gas", name + ".gas");

    static Ds2PanelDocument LoadDoc(Func<string, Ds2PanelDocument?> load,
        string path, string fallbackName) =>
        load(path) ?? new Ds2PanelDocument { Name = fallbackName };

    Ds2PanelDocument BookDoc(Ds2JournalBook book) => book switch
    {
        Ds2JournalBook.MapBook => _mapbook,
        Ds2JournalBook.LoreBook => _lorebook,
        Ds2JournalBook.Bestiary => _bestiary,
        Ds2JournalBook.Handbook => _handbook,
        _ => _questbook,
    };

    string BookTabWidget(Ds2JournalBook book) => book switch
    {
        Ds2JournalBook.MapBook => "book_button_mapbook",
        Ds2JournalBook.LoreBook => "book_button_lorebook",
        Ds2JournalBook.Bestiary => "book_button_bestiary",
        Ds2JournalBook.Handbook => "book_button_handbook",
        _ => "book_button_questbook",
    };

    static Ds2JournalBook? BookFromTab(string name) => name switch
    {
        "book_button_questbook" => Ds2JournalBook.QuestBook,
        "book_button_mapbook" => Ds2JournalBook.MapBook,
        "book_button_lorebook" => Ds2JournalBook.LoreBook,
        "book_button_bestiary" => Ds2JournalBook.Bestiary,
        "book_button_handbook" => Ds2JournalBook.Handbook,
        _ => null,
    };

    Ds2PanelDocument? PageDoc() => Page switch
    {
        Ds2JournalPage.QuestSummary => _pageQuestSummary,
        Ds2JournalPage.QuestTasks => _pageQuestTasks,
        Ds2JournalPage.TaskList => _pageTaskList,
        Ds2JournalPage.PlayerStats => _pagePlayerStats,
        Ds2JournalPage.HandbookPage => _handbookPages[0],
        Ds2JournalPage.ImagePage => _pageImage,
        Ds2JournalPage.MapPage => _pageMap,
        _ => null,
    };
}
