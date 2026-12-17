using System.Numerics;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, Ds2CharacterContext ctx)
    {
        if (icons is null) return;
        DrawHeaderTabs(r, icons, text, vw, vh, ctx);
        if (Tab == Ds2CharacterTab.Inventory)
            DrawInventoryTab(r, icons, text, vw, vh, ctx);
        else if (Tab == Ds2CharacterTab.Specialties)
            DrawSkillsTab(r, icons, text, vw, vh, ctx);
        else
            SpellBook.Draw(r, icons, text, vw, vh, ctx.SpellSlots, ctx.State,
                ctx.SpellIcon, HoverName, PressedName, ctx.State.HasSpellbook,
                ctx.State.SpellbookTitle);
    }
}
