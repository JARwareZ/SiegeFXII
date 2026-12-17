using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2JournalScreenTests
{
    static Ds2JournalResult Click(Ds2JournalScreen screen, Ds2PanelDocument doc,
        string name, QuestJournal journal, int vw = 1280, int vh = 720)
    {
        var r = Ds2JournalFixtures.Renderer();
        var rect = Ds2PanelRenderer.Transform(doc, vw, vh).Map(doc.Find(name)!.Rect);
        float x = (rect.X0 + rect.X1) * 0.5f;
        float y = (rect.Y0 + rect.Y1) * 0.5f;
        screen.OnMouseMove(r, vw, vh, x, y, journal);
        screen.OnMouseDown(r, vw, vh, x, y, journal);
        return screen.OnMouseUp(r, vw, vh, x, y, journal);
    }

    static QuestJournal Journal(int count = 2)
    {
        var journal = new QuestJournal();
        for (int i = 0; i < count; i++) journal.AddActive($"quest_{i}");
        return journal;
    }

    [Fact]
    public void ParsesSyntheticJournalDocsAndRoutesChrome()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal();
        screen.Open();
        Assert.Equal(18, screen.Documents.Count);
        var root = screen.Documents[0];
        Assert.Equal(7, root.Widgets.Count);
        Assert.Equal(new Ds2UiRect(93, 10, 192, 54),
            root.Find("book_button_questbook")!.Rect);
        var mapped = Ds2PanelRenderer.Transform(root, 1280, 720)
            .Map(root.Find("book_button_questbook")!.Rect);
        Assert.Equal(271.6f, mapped.X0, 2);
        Assert.Equal(12f, mapped.Y0, 2);
        Assert.Equal(390.4f, mapped.X1, 2);
        Assert.Equal(64.8f, mapped.Y1, 2);

        var r = Ds2JournalFixtures.Renderer();
        var close = Ds2JournalFixtures.Center(root, "button_journal_close", 1280, 720);
        screen.OnMouseMove(r, 1280, 720, close.X, close.Y, journal);
        Assert.Equal("button_journal_close", screen.HoverName);
        screen.OnMouseDown(r, 1280, 720, close.X, close.Y, journal);
        var result = screen.OnMouseUp(r, 1280, 720, close.X, close.Y, journal);
        Assert.Equal(Ds2JournalAction.Close, result.Action);
        Assert.True(screen.ConsumeCloseRequest());
        Assert.False(screen.ConsumeCloseRequest());

        screen.Open();
        var tab = Click(screen, root, "book_button_handbook", journal);
        Assert.Equal(Ds2JournalAction.BookChanged, tab.Action);
        Assert.Equal((int)Ds2JournalBook.Handbook, tab.Index);
        Assert.Equal(Ds2JournalBook.Handbook, screen.Book);
        var key = screen.OnKey(Ds2JournalKey.Left, journal);
        Assert.Equal(Ds2JournalAction.BookChanged, key.Action);
        Assert.Equal(Ds2JournalBook.Bestiary, screen.Book);
        Assert.Equal(Ds2JournalAction.Close,
            screen.OnKey(Ds2JournalKey.Escape, journal).Action);
    }

    [Fact]
    public void SelectsQuestsOpensSummaryAndNavigatesPages()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal();
        screen.ResolveQuestDetails = e => new Ds2JournalQuestDetails(
            "Left", "Right", "b_icon",
            new[] { new Ds2JournalTask("Task 1", "Do it", false) });
        screen.Open();
        var questDoc = screen.Documents[1];

        var key = screen.OnKey(Ds2JournalKey.Down, journal);
        Assert.Equal(Ds2JournalAction.SelectionChanged, key.Action);
        Assert.Equal(1, key.Index);
        Assert.Equal("quest_1", screen.SelectedQuestKey);

        var click = Click(screen, questDoc, "button_quest_1", journal);
        Assert.Equal(Ds2JournalAction.SelectionChanged, click.Action);
        Assert.Equal(0, click.Index);
        Assert.Equal("quest_0", screen.SelectedQuestKey);

        var open = Click(screen, questDoc, "details_button", journal);
        Assert.Equal(Ds2JournalAction.PageOpened, open.Action);
        Assert.Equal(Ds2JournalPage.QuestSummary, screen.Page);

        var summaryDoc = screen.Documents[7];
        var back = Click(screen, summaryDoc, "back_button", journal);
        Assert.Equal(Ds2JournalAction.PageClosed, back.Action);
        Assert.Equal(Ds2JournalPage.None, screen.Page);

        screen.ShowPage(Ds2JournalPage.QuestSummary);
        Assert.Equal(Ds2JournalAction.PageClosed,
            screen.OnKey(Ds2JournalKey.Escape, journal).Action);
        Assert.Equal(Ds2JournalPage.None, screen.Page);
        Assert.Equal(Ds2JournalAction.Close,
            screen.OnKey(Ds2JournalKey.Escape, journal).Action);
    }

    [Fact]
    public void PagesLongQuestListsAndSwitchesQuestTabs()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal(12);
        screen.Open();
        var questDoc = screen.Documents[1];
        var next = Click(screen, questDoc, "button_questlist_next", journal);
        Assert.Equal(Ds2JournalAction.PageChanged, next.Action);
        Assert.Equal(10, screen.QuestListOffset);
        var back = Click(screen, questDoc, "button_questlist_prev", journal);
        Assert.Equal(0, screen.QuestListOffset);
        Assert.Equal(Ds2JournalAction.PageChanged,
            screen.OnKey(Ds2JournalKey.PageDown, journal).Action);
        Assert.Equal(10, screen.QuestListOffset);
        Assert.Equal(Ds2JournalAction.PageChanged,
            screen.OnKey(Ds2JournalKey.PageUp, journal).Action);
        Assert.Equal(0, screen.QuestListOffset);

        var secondary = Click(screen, questDoc, "tab_secondary_quests", journal);
        Assert.Equal(Ds2JournalAction.PageChanged, secondary.Action);
        Assert.False(screen.PrimaryQuests);
        var primary = Click(screen, questDoc, "tab_primary_quests", journal);
        Assert.True(screen.PrimaryQuests);
        Assert.Equal(Ds2JournalAction.PageChanged, primary.Action);

        screen.IsSecondaryQuest = e => e.Key == "quest_1";
        screen.Open();
        screen.OnKey(Ds2JournalKey.Down, journal);
        Assert.Equal("quest_2", screen.SelectedQuestKey);
    }
}
