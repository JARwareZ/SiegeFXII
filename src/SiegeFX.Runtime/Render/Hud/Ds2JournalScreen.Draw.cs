using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2JournalScreen
{
    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        QuestJournal journal)
    {
        if (icons is not null)
            r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
                new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.55f));
        var chrome = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => BookFromTab(w.Name) == Book,
        };
        r.DrawDocument(icons, text, null, _journal, vw, vh, chrome);
        if (Page != Ds2JournalPage.None)
            DrawPage(r, icons, text, vw, vh, journal);
        else if (Book == Ds2JournalBook.QuestBook)
            DrawQuestBook(r, icons, text, vw, vh, journal);
        else if (Book == Ds2JournalBook.MapBook)
            r.DrawDocument(icons, text, null, _mapbook, vw, vh, new Ds2PanelState
            { HoverName = HoverName, PressedName = PressedName });
        else
            DrawLibraryBook(r, icons, text, vw, vh);
    }
}
