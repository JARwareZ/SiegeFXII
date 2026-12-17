using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    void DrawTaskList(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        var entry = SelectedQuestForPage(journal);
        var details = entry is null ? null : DetailsFor(entry);
        var tasks = details?.Tasks ?? Array.Empty<Ds2JournalTask>();
        int maxOffset = tasks.Count <= 5 ? 0 : ((tasks.Count - 1) / 5) * 5;
        TaskListOffset = Math.Clamp(TaskListOffset, 0, maxOffset);
        int shown = Math.Min(5, Math.Max(0, tasks.Count - TaskListOffset));
        static int Slot(string n, string prefix)
        {
            int v = ParseSlot(n, prefix);
            return v >= 1 && v <= 5 ? v - 1 : -1;
        }
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                string n = w.Name;
                int slot = Slot(n, "text_task_summary_");
                if (slot < 0) slot = Slot(n, "checkbox_task_summary_");
                if (slot < 0) slot = Slot(n, "checkbox_task_frame_");
                if (slot < 0) slot = Slot(n, "checkbox_task_x_");
                if (slot >= 0)
                {
                    if (slot >= shown) return false;
                    if (n.StartsWith("checkbox_task_x_", StringComparison.Ordinal)) return false;
                    if (n.StartsWith("checkbox_task_frame_", StringComparison.Ordinal))
                        return tasks[TaskListOffset + slot].Completed;
                    return true;
                }
                if (n == "button_tasklist_prev") return TaskListOffset > 0;
                if (n == "button_tasklist_next") return TaskListOffset + 5 < tasks.Count;
                return true;
            },
            Checked = w =>
            {
                int slot = Slot(w.Name, "checkbox_task_summary_");
                return slot >= 0 && slot < shown
                    && tasks[TaskListOffset + slot].Completed;
            },
            Text = w =>
            {
                int slot = Slot(w.Name, "text_task_summary_");
                if (slot >= 0 && slot < shown)
                {
                    var task = tasks[TaskListOffset + slot];
                    string label = string.IsNullOrWhiteSpace(task.Title)
                        ? task.Description : task.Title;
                    return $"{TaskListOffset + slot + 1}. {label}";
                }
                if (w.Name is "text_quest_summary_title" or "entry_title_text")
                    return entry is null ? "" : QuestTitle(entry);
                return null;
            },
        };
        r.DrawDocument(icons, text, null, _pageTaskList, vw, vh, state);
    }

}
