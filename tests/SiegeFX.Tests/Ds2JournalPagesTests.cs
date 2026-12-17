using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2JournalPagesTests
{
    static Ds2JournalResult Click(Ds2JournalScreen screen, Ds2PanelDocument doc,
        string name, QuestJournal journal)
    {
        var r = Ds2JournalFixtures.Renderer();
        var rect = Ds2PanelRenderer.Transform(doc, 800, 600).Map(doc.Find(name)!.Rect);
        float x = (rect.X0 + rect.X1) * 0.5f;
        float y = (rect.Y0 + rect.Y1) * 0.5f;
        screen.OnMouseMove(r, 800, 600, x, y, journal);
        screen.OnMouseDown(r, 800, 600, x, y, journal);
        return screen.OnMouseUp(r, 800, 600, x, y, journal);
    }

    static QuestJournal Journal()
    {
        var journal = new QuestJournal();
        journal.AddActive("quest_alpha");
        return journal;
    }

    [Fact]
    public void SelectsLibraryEntriesAndOpensHandbookPage()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal();
        screen.ResolveBookEntries = book => new[]
        {
            new Ds2JournalBookEntry("Entry A", "Summary A", "Left A", "Right A",
                "b_icon", "b_image"),
            new Ds2JournalBookEntry("Entry B", "Summary B", "Left B", "Right B",
                null, null),
        };
        screen.Open(Ds2JournalBook.Handbook);
        var handbookDoc = screen.Documents[2];
        var select = Click(screen, handbookDoc, "entry_button_1", journal);
        Assert.Equal(Ds2JournalAction.SelectionChanged, select.Action);
        Assert.Equal(1, select.Index);
        Assert.Equal(1, screen.SelectedLibraryIndex);

        var open = Click(screen, handbookDoc, "details_button", journal);
        Assert.Equal(Ds2JournalAction.PageOpened, open.Action);
        Assert.Equal(Ds2JournalPage.HandbookPage, screen.Page);
        var pageDoc = screen.Documents[13];
        Assert.NotNull(pageDoc.Find("back_button"));
        var back = Click(screen, pageDoc, "back_button", journal);
        Assert.Equal(Ds2JournalAction.PageClosed, back.Action);
        Assert.Equal(Ds2JournalPage.None, screen.Page);

        screen.Open(Ds2JournalBook.Handbook);
        var down = screen.OnKey(Ds2JournalKey.Down, journal);
        Assert.Equal(Ds2JournalAction.SelectionChanged, down.Action);
        Assert.Equal(1, screen.SelectedLibraryIndex);
        Assert.Equal(Ds2JournalAction.PageOpened,
            screen.OnKey(Ds2JournalKey.Enter, journal).Action);
        Assert.Equal(Ds2JournalAction.PageClosed,
            screen.OnKey(Ds2JournalKey.Backspace, journal).Action);
    }

    [Fact]
    public void BindsQuestTasksAndTaskListPaging()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal();
        var tasks = new[] { "T1", "T2", "T3", "T4", "T5", "T6", "T7" }
            .Select((t, i) => new Ds2JournalTask(t, "D" + t, i == 0)).ToArray();
        screen.ResolveQuestDetails = e => new Ds2JournalQuestDetails(
            "Left", "Right", null, tasks);
        screen.Open();
        var questDoc = screen.Documents[1];
        Click(screen, questDoc, "button_quest_1", journal);
        screen.ShowPage(Ds2JournalPage.QuestTasks);
        var tasksDoc = screen.Documents[8];
        Assert.Equal(Ds2JournalAction.PageClosed,
            Click(screen, tasksDoc, "back_button", journal).Action);

        screen.ShowPage(Ds2JournalPage.TaskList);
        var listDoc = screen.Documents[9];
        Assert.NotNull(listDoc.Find("checkbox_task_summary_1"));
        var next = Click(screen, listDoc, "button_tasklist_next", journal);
        Assert.Equal(Ds2JournalAction.PageChanged, next.Action);
        Assert.Equal(5, screen.TaskListOffset);
        Assert.Equal(Ds2JournalAction.PageChanged,
            screen.OnKey(Ds2JournalKey.PageUp, journal).Action);
        Assert.Equal(0, screen.TaskListOffset);
    }

    [Fact]
    public void SwitchesPlayerStatsTabsAndPages()
    {
        var screen = Ds2JournalFixtures.NewScreen();
        var journal = Journal();
        screen.ResolvePlayerStats = tab => tab switch
        {
            0 => new[] { "Kills 3", "Deaths 1" },
            1 => new[] { "Melee EXP 10" },
            _ => new[] { "Gold 50" },
        };
        screen.Open();
        screen.ShowPage(Ds2JournalPage.PlayerStats);
        var statsDoc = screen.Documents[10];
        var tab = Click(screen, statsDoc, "stat_tab_1", journal);
        Assert.Equal(Ds2JournalAction.PageChanged, tab.Action);
        Assert.Equal(1, screen.StatsTab);
        var next = screen.OnKey(Ds2JournalKey.Right, journal);
        Assert.Equal(Ds2JournalAction.PageChanged, next.Action);
        Assert.Equal(2, screen.StatsTab);
        var prev = screen.OnKey(Ds2JournalKey.Left, journal);
        Assert.Equal(1, screen.StatsTab);
        Assert.Equal(Ds2JournalAction.PageClosed,
            screen.OnKey(Ds2JournalKey.Escape, journal).Action);
        Assert.Equal(Ds2JournalPage.None, screen.Page);
    }
}
