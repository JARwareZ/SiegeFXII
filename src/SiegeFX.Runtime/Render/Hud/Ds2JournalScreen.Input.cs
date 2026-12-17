using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        QuestJournal journal)
    {
        HoverName = HitName(r, vw, vh, px, py, journal);
    }

    public bool OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        QuestJournal journal)
    {
        var hit = HitName(r, vw, vh, px, py, journal);
        PressedName = hit;
        return hit is not null || InsideJournal(vw, vh, px, py);
    }

    public Ds2JournalResult OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        QuestJournal journal)
    {
        var hit = HitName(r, vw, vh, px, py, journal);
        string? pressed = PressedName;
        PressedName = null;
        if (hit is null || !string.Equals(hit, pressed, StringComparison.Ordinal))
            return Ds2JournalResult.None;
        return Activate(hit, journal);
    }

    Ds2JournalResult Activate(string hit, QuestJournal journal)
    {
        if (hit == JournalClose)
        {
            _closeRequested = true;
            return new Ds2JournalResult(Ds2JournalAction.Close);
        }
        if (BookFromTab(hit) is { } book)
        {
            bool changed = Book != book || Page != Ds2JournalPage.None;
            Book = book;
            Page = Ds2JournalPage.None;
            QuestListOffset = LibraryOffset = TaskListOffset = 0;
            SelectedLibraryIndex = -1;
            HoverName = null;
            return changed ? new Ds2JournalResult(Ds2JournalAction.BookChanged, (int)book)
                : Ds2JournalResult.None;
        }
        if (Page != Ds2JournalPage.None)
            return ActivatePage(hit, journal);

        if (Book == Ds2JournalBook.QuestBook)
            return ActivateQuestBook(hit, journal);
        if (Book == Ds2JournalBook.MapBook) return Ds2JournalResult.None;
        return ActivateLibrary(hit);
    }
}
