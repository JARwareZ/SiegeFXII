using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static partial class Ds2JournalFixtures
{
    const string Base = "/ui/interfaces/backend/journal/";
    const string Book = Base + "journal.gas";
    const string QuestBook = Base + "books/questbook/questbook.gas";
    const string Handbook = Base + "books/handbook/handbook.gas";
    const string Summary = Base + "pages/page_questsummary/page_questsummary.gas";
    const string Tasks = Base + "pages/page_questtasks/page_questtasks.gas";
    const string TaskList = Base + "pages/page_tasklist/page_tasklist.gas";
    const string Stats = Base + "pages/page_playerstats/page_playerstats.gas";
    const string HandbookPage = Base + "pages/page_handbook_1/page_handbook_1.gas";

    static void W(StringBuilder sb, string header, string body) =>
        sb.AppendLine($"[{header}] {{ {body} }}");

    static string JournalGas()
    {
        var sb = new StringBuilder("[t:interface,n:journal] {\n");
        W(sb, "t:window,n:journal_background_01",
            "rect = 88,52,344,308; texture = b_bg;");
        var tabs = new[]
        {
            ("book_button_questbook", 93), ("book_button_mapbook", 191),
            ("book_button_lorebook", 289), ("book_button_bestiary", 387),
            ("book_button_handbook", 485),
        };
        foreach (var (name, x) in tabs)
            W(sb, $"t:tab,n:{name}",
                $"rect = {x},10,{x + 99},54; texture = b_tab-down;");
        W(sb, "t:button,n:button_journal_close",
            "rect = 582,21,614,53; texture = b_close;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string QuestBookGas()
    {
        var sb = new StringBuilder("[t:interface,n:questbook] {\n");
        W(sb, "t:tab,n:tab_primary_quests", "rect = 109,72,237,136; texture = b_tab;");
        W(sb, "t:tab,n:tab_secondary_quests", "rect = 224,72,352,136; texture = b_tab;");
        for (int i = 1; i <= 10; i++)
        {
            int col = i <= 5 ? 0 : 1;
            int row = i <= 5 ? i - 1 : i - 6;
            int x = col == 0 ? 160 : 398;
            int fx = col == 0 ? 110 : 348;
            int y = 125 + row * 69;
            W(sb, $"t:button,n:button_quest_{i}",
                $"rect = {x},{y},{x + 180},{y + 69}; texture = b_sel;");
            W(sb, $"t:text_box,n:text_quest_{i}",
                $"rect = {x + 12},{y + 7},{x + 180},{y + 57}; text = \"Q{i}\";");
            W(sb, $"t:window,n:entry_frame_{i}",
                $"rect = {fx},{y},{fx + 64},{y + 64}; texture = b_frame;");
            W(sb, $"t:window,n:entry_check_{i}",
                $"rect = {fx},{y},{fx + 64},{y + 64}; texture = b_check;");
            W(sb, $"t:window,n:entry_x_{i}",
                $"rect = {fx},{y},{fx + 64},{y + 64}; texture = b_x;");
            W(sb, $"t:button,n:entry_icon_{i}",
                $"rect = {fx + 11},{y + 6},{fx + 75},{y + 70}; texture = b_frame;");
        }
        W(sb, "t:button,n:details_button", "rect = 293,504,408,536; texture = b_det;");
        W(sb, "t:button,n:button_questlist_prev", "rect = 114,475,178,539; texture = b_prev;");
        W(sb, "t:button,n:button_questlist_next", "rect = 519,480,583,544; texture = b_next;");
        W(sb, "t:text,n:page_left_text", "rect = 119,505,349,531;");
        W(sb, "t:text,n:page_right_text", "rect = 351,505,581,531;");
        sb.AppendLine("}");
        return sb.ToString();
    }
    internal static Ds2PanelRenderer Renderer() => new(null!, null!);

    internal static (float X, float Y) Center(Ds2PanelDocument doc, string name,
        int vw = 800, int vh = 600)
    {
        var rect = Ds2PanelRenderer.Transform(doc, vw, vh)
            .Map(doc.Find(name)!.Rect);
        return ((rect.X0 + rect.X1) * 0.5f, (rect.Y0 + rect.Y1) * 0.5f);
    }
}
