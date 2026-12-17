using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    void DrawPage(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        switch (Page)
        {
            case Ds2JournalPage.QuestSummary:
                DrawQuestSummary(r, icons, text, vw, vh, journal);
                break;
            case Ds2JournalPage.QuestTasks:
                DrawQuestTasks(r, icons, text, vw, vh, journal);
                break;
            default:
                DrawAuxPage(r, icons, text, vw, vh, journal);
                break;
        }
    }

    void DrawQuestSummary(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        var entry = SelectedQuestForPage(journal);
        var details = entry is null ? null : DetailsFor(entry);
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                if (w.Name is "quest_description_0" or "quest_description_1") return false;
                if (w.Name == "window_quest_icon")
                    return !string.IsNullOrWhiteSpace(details?.IconTexture);
                return true;
            },
            Texture = w => w.Name switch
            {
                "window_quest_frame" => entry is null ? null : FrameTexture(entry),
                "window_quest_icon" => details?.IconTexture,
                _ => null,
            },
            Text = w => w.Name == "text_quest_title"
                ? entry is null ? "" : QuestTitle(entry) : null,
        };
        r.DrawDocument(icons, text, null, _pageQuestSummary, vw, vh, state);
        if (details is null) return;
        DrawClippedText(text, _pageQuestSummary, "quest_description_0",
            details.DescriptionLeft, vw, vh);
        DrawClippedText(text, _pageQuestSummary, "quest_description_1",
            details.DescriptionRight, vw, vh);
    }

    static int TaskIndex(string name, string prefix)
    {
        int n = ParseSlot(name, prefix);
        return n >= 0 && n <= 5 ? n : -1;
    }

    void DrawQuestTasks(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        var entry = SelectedQuestForPage(journal);
        var details = entry is null ? null : DetailsFor(entry);
        var tasks = details?.Tasks ?? Array.Empty<Ds2JournalTask>();
        int shown = Math.Min(6, tasks.Count);
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                string n = w.Name;
                if (n is "text_quest_title" or "window_quest_frame"
                    or "window_quest_icon" or "quest_description_0" or "page_right_text")
                    return false;
                int check = TaskIndex(n, "checkbox_task_");
                if (check >= 0) return check < shown;
                int title = TaskIndex(n, "text_entry_title_");
                if (title >= 0) return title < shown;
                int desc = TaskIndex(n, "text_entry_desc_");
                if (desc >= 0) return false;
                return true;
            },
            Checked = w =>
            {
                int check = TaskIndex(w.Name, "checkbox_task_");
                return check >= 0 && check < tasks.Count && tasks[check].Completed;
            },
            Text = w =>
            {
                int title = TaskIndex(w.Name, "text_entry_title_");
                if (title >= 0 && title < tasks.Count) return tasks[title].Title;
                if (w.Name == "page_left_text") return "Page 1 of 1";
                return null;
            },
        };
        r.DrawDocument(icons, text, null, _pageQuestTasks, vw, vh, state);
        for (int i = 0; i < shown; i++)
            DrawClippedText(text, _pageQuestTasks, $"text_entry_desc_{i}",
                tasks[i].Description, vw, vh);
    }
}
