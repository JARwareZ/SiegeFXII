using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    void DrawAuxPage(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, QuestJournal journal)
    {
        switch (Page)
        {
            case Ds2JournalPage.TaskList:
                DrawTaskList(r, icons, text, vw, vh, journal);
                break;
            case Ds2JournalPage.PlayerStats:
                DrawPlayerStats(r, icons, text, vw, vh);
                break;
            case Ds2JournalPage.HandbookPage:
            case Ds2JournalPage.ImagePage:
                DrawEntryPage(r, icons, text, vw, vh);
                break;
            case Ds2JournalPage.MapPage:
                r.DrawDocument(icons, text, null, _pageMap, vw, vh, new Ds2PanelState
                { HoverName = HoverName, PressedName = PressedName });
                break;
        }
    }

    void DrawPlayerStats(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh)
    {
        var lines = ResolvePlayerStats?.Invoke(StatsTab) ?? Array.Empty<string>();
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                int slot = ParseSlot(w.Name, "text_stat_");
                return slot < 1 || slot > 5 || slot <= lines.Count;
            },
            Text = w =>
            {
                int slot = ParseSlot(w.Name, "text_stat_");
                return slot >= 1 && slot <= lines.Count ? lines[slot - 1] : null;
            },
        };
        r.DrawDocument(icons, text, null, _pagePlayerStats, vw, vh, state);
    }

    void DrawEntryPage(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh)
    {
        var entry = SelectedLibraryEntry();
        var doc = PageDoc();
        if (doc is null) return;
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w =>
            {
                if (!w.Visible) return false;
                if (w.Name is "entry_description_0" or "entry_description_1"
                    or "entry_summary_text") return false;
                if (w.Name is "entry_image_icon" or "entry_image_0")
                    return !string.IsNullOrWhiteSpace(entry?.ImageTexture)
                        || !string.IsNullOrWhiteSpace(entry?.IconTexture);
                if (w.Name is "entry_image_1" or "entry_image_2") return false;
                return true;
            },
            Texture = w => w.Name switch
            {
                "entry_image_icon" => entry?.IconTexture ?? entry?.ImageTexture,
                "entry_image_0" => entry?.ImageTexture ?? entry?.IconTexture,
                _ => null,
            },
            Text = w => w.Name switch
            {
                "text_entry_title" or "text_entry_title_handbook" or "entry_title_text"
                    or "text_item_title" => entry?.Title ?? "",
                _ => null,
            },
        };
        r.DrawDocument(icons, text, null, doc, vw, vh, state);
        if (entry is null) return;
        DrawClippedText(text, doc, "entry_description_0", entry.DescriptionLeft, vw, vh);
        DrawClippedText(text, doc, "entry_description_1", entry.DescriptionRight, vw, vh);
        DrawClippedText(text, doc, "entry_summary_text", entry.Summary, vw, vh);
    }
}
