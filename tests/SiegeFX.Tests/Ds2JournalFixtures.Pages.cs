using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static partial class Ds2JournalFixtures
{
    static string TaskListGas()
    {
        var sb = new StringBuilder("[t:interface,n:page_tasklist] {\n");
        for (int i = 1; i <= 5; i++)
        {
            int y = 128 + (i - 1) * 81;
            W(sb, $"t:text_box,n:text_task_summary_{i}",
                $"rect = 643,{y},779,{y + 77}; text = \"Task{i}\";");
            W(sb, $"t:window,n:checkbox_task_frame_{i}",
                $"rect = 620,{y},636,{y + 16}; texture = b_frame;");
            W(sb, $"t:checkbox,n:checkbox_task_summary_{i}",
                $"rect = 620,{y},636,{y + 16}; texture = b_ring;");
            W(sb, $"t:window,n:checkbox_task_x_{i}",
                $"rect = 620,{y},636,{y + 16}; texture = b_x;");
        }
        W(sb, "t:text_box,n:text_quest_summary_title", "rect = 625,75,782,100;");
        W(sb, "t:button,n:button_tasklist_prev", "rect = 686,95,718,127; texture = b_prev;");
        W(sb, "t:button,n:button_tasklist_next", "rect = 695,515,727,547; texture = b_next;");
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string StatsGas()
    {
        var sb = new StringBuilder("[t:interface,n:page_playerstats] {\n");
        for (int i = 0; i < 3; i++)
        {
            W(sb, $"t:button,n:stat_tab_{i}",
                $"rect = {166 + i * 105},130,{271 + i * 105},170; texture = b_tab;");
            W(sb, $"t:text,n:text_stat_tab_{i}",
                $"rect = {177 + i * 105},142,{271 + i * 105},170; text = \"Tab{i}\";");
        }
        for (int i = 1; i <= 5; i++)
        {
            int y = 187 + (i - 1) * 40;
            W(sb, $"t:button,n:button_stat_{i}", $"rect = 177,{y},447,{y + 30};");
            W(sb, $"t:text_box,n:text_stat_{i}",
                $"rect = 177,{y},447,{y + 30}; text = \"stat {i}\";");
        }
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string HandbookPageGas()
    {
        var sb = new StringBuilder("[t:interface,n:page_handbook_1] {\n");
        W(sb, "t:text,n:text_entry_title_handbook",
            "rect = 113,70,311,100; text = \"Handbook\";");
        W(sb, "t:text_box,n:text_item_title", "rect = 182,129,338,180;");
        W(sb, "t:text_box,n:entry_title_text", "rect = 620,59,785,111;");
        W(sb, "t:text_box,n:entry_description_0", "rect = 124,190,335,490;");
        W(sb, "t:text_box,n:entry_description_1", "rect = 358,128,573,490;");
        W(sb, "t:text_box,n:entry_summary_text", "rect = 627,120,780,487;");
        W(sb, "t:window,n:entry_image_icon", "rect = 131,128,195,192;");
        W(sb, "t:window,n:entry_image_0", "rect = 197,200,261,264;");
        W(sb, "t:window,n:entry_frame_icon", "rect = 120,122,184,186;");
        W(sb, "t:button,n:back_button", "rect = 293,504,408,536; texture = b_back;");
        sb.AppendLine("}");
        return sb.ToString();
    }

}
