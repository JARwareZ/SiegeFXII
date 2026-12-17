using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    void DrawQuestBook(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        var entries = VisibleEntries(journal);
        EnsureQuestSelection(entries);
        ClampQuestOffset(entries);
        var pages = QuestPages(entries);
        bool hasSelection = SelectedEntry(entries) is not null;
        bool canPrev = QuestListOffset > 0;
        bool canNext = QuestListOffset + 10 < entries.Count;
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => w.Name == "tab_primary_quests" ? PrimaryQuests
                : w.Name == "tab_secondary_quests" && !PrimaryQuests,
            Visible = w =>
            {
                if (!w.Visible) return false;
                string n = w.Name;
                int slot = SlotOf(n, "button_quest_", 1, 10);
                if (slot < 0) slot = SlotOf(n, "text_quest_", 1, 10);
                if (slot < 0) slot = SlotOf(n, "entry_frame_", 1, 10);
                if (slot < 0) slot = SlotOf(n, "entry_check_", 1, 10);
                if (slot < 0) slot = SlotOf(n, "entry_x_", 1, 10);
                if (slot < 0) slot = SlotOf(n, "entry_icon_", 1, 10);
                if (slot >= 1)
                {
                    int index = QuestListOffset + slot - 1;
                    bool populated = index < entries.Count;
                    if (n.StartsWith("button_quest_", StringComparison.Ordinal))
                        return populated && entries[index].Key == SelectedQuestKey;
                    if (n.StartsWith("entry_check_", StringComparison.Ordinal))
                        return populated && entries[index].State == QuestState.Completed;
                    if (n.StartsWith("entry_x_", StringComparison.Ordinal))
                        return populated && entries[index].State == QuestState.Failed;
                    if (n.StartsWith("entry_icon_", StringComparison.Ordinal))
                        return populated && !string.IsNullOrWhiteSpace(
                            ResolveQuestIcon?.Invoke(entries[index]));
                    return populated;
                }
                if (n == "page_right_text") return pages.ShowRight;
                if (n is "button_questlist_prev" or "button_questlist_arrow_prev")
                    return canPrev;
                if (n is "button_questlist_next" or "button_questlist_arrow_next")
                    return canNext;
                if (n == "details_button") return hasSelection;
                return true;
            },
            Disabled = w => w.Name == "details_button" && !hasSelection,
            Texture = w =>
            {
                string n = w.Name;
                int slot = SlotOf(n, "entry_frame_", 1, 10);
                if (slot >= 1 && QuestListOffset + slot - 1 < entries.Count)
                    return FrameTexture(entries[QuestListOffset + slot - 1]);
                slot = SlotOf(n, "entry_icon_", 1, 10);
                if (slot >= 1 && QuestListOffset + slot - 1 < entries.Count)
                    return ResolveQuestIcon?.Invoke(entries[QuestListOffset + slot - 1]);
                if (n is "tab_primary_quests" or "tab_secondary_quests")
                {
                    bool active = n == "tab_primary_quests" ? PrimaryQuests : !PrimaryQuests;
                    string stateName = PressedName == n ? "down"
                        : HoverName == n ? "over" : active ? "up" : "down";
                    return $"b_gui_ig_m_journal_questtab-{stateName}";
                }
                return null;
            },
            Text = w =>
            {
                string n = w.Name;
                int slot = SlotOf(n, "text_quest_", 1, 10);
                if (slot >= 1)
                {
                    int index = QuestListOffset + slot - 1;
                    return index < entries.Count ? QuestTitle(entries[index]) : "";
                }
                if (n == "page_left_text")
                    return $"Page {pages.LeftPage} of {pages.TotalPages}";
                if (n == "page_right_text")
                    return $"Page {pages.RightPage} of {pages.TotalPages}";
                return null;
            },
        };
        r.DrawDocument(icons, text, null, _questbook, vw, vh, state);
    }

}
