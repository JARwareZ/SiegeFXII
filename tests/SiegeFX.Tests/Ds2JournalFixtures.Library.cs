using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static partial class Ds2JournalFixtures
{
    static string LibraryGas(string root)
    {
        var sb = new StringBuilder($"[t:interface,n:{root}] {{\n");
        for (int i = 0; i < 10; i++)
        {
            int col = i < 5 ? 0 : 1;
            int row = i < 5 ? i : i - 5;
            int x = col == 0 ? 160 : 398;
            int fx = col == 0 ? 110 : 348;
            int y = 125 + row * 69;
            W(sb, $"t:button,n:entry_button_{i}",
                $"rect = {x},{y},{x + 180},{y + 69}; texture = b_sel;");
            W(sb, $"t:text_box,n:entry_text_{i}",
                $"rect = {x + 12},{y + 7},{x + 180},{y + 57}; text = \"E{i}\";");
            W(sb, $"t:window,n:entry_frame_{i}",
                $"rect = {fx},{y},{fx + 64},{y + 64}; texture = b_frame;");
            W(sb, $"t:button,n:entry_icon_{i}",
                $"rect = {fx + 11},{y + 6},{fx + 75},{y + 70}; texture = b_frame;");
        }
        W(sb, "t:text_box,n:entry_title_text", "rect = 620,59,785,111; text = \"Title\";");
        W(sb, "t:text_box,n:entry_summary_text", "rect = 627,120,780,487; text = \"Summary\";");
        W(sb, "t:button,n:details_button", "rect = 293,504,408,536; texture = b_det;");
        W(sb, "t:button,n:button_page_left", "rect = 114,475,178,539; texture = b_prev;");
        W(sb, "t:button,n:button_page_right", "rect = 519,480,583,544; texture = b_next;");
        W(sb, "t:text,n:page_left_text", "rect = 119,505,349,531;");
        W(sb, "t:text,n:page_right_text", "rect = 351,505,581,531;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string SummaryGas()
    {
        var sb = new StringBuilder("[t:interface,n:page_questsummary] {\n");
        W(sb, "t:text_box,n:text_quest_title", "rect = 182,129,338,180; text = \"T\";");
        W(sb, "t:text_box,n:quest_description_0", "rect = 124,194,335,532; text = \"D0\";");
        W(sb, "t:text_box,n:quest_description_1", "rect = 358,128,573,532; text = \"D1\";");
        W(sb, "t:window,n:window_quest_frame",
            "rect = 120,122,184,186; texture = b_gui_ig_m_journal_frame-empty;");
        W(sb, "t:window,n:window_quest_icon", "rect = 131,128,195,192;");
        W(sb, "t:button,n:back_button", "rect = 293,504,408,536; texture = b_back;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string TasksGas()
    {
        var sb = new StringBuilder("[t:interface,n:page_questtasks] {\n");
        W(sb, "t:button,n:back_button", "rect = 293,504,408,536; texture = b_back;");
        for (int i = 0; i < 3; i++)
        {
            int y = 140 + i * 123;
            int x = i < 3 ? 127 : 362;
            W(sb, $"t:checkbox,n:checkbox_task_{i}",
                $"rect = {x},{y},{x + 16},{y + 16}; texture = b_box;");
            W(sb, $"t:text_box,n:text_entry_title_{i}",
                $"rect = 150,125,340,171; text = \"Title{i}\";");
            W(sb, $"t:text_box,n:text_entry_desc_{i}",
                $"rect = 131,173,339,245; text = \"Desc{i}\";");
        }
        W(sb, "t:text_box,n:text_quest_title", "rect = 182,129,338,180; text = \"T\";");
        W(sb, "t:window,n:window_quest_frame", "rect = 120,122,184,186;");
        W(sb, "t:window,n:window_quest_icon", "rect = 131,128,195,192;");
        W(sb, "t:text_box,n:quest_description_0", "rect = 124,194,335,532;");
        W(sb, "t:text,n:page_left_text", "rect = 119,505,349,531;");
        W(sb, "t:text,n:page_right_text", "rect = 351,505,581,531;");
        sb.AppendLine("}");
        return sb.ToString();
    }

}
