using System.Globalization;
using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    static readonly string[] MainBars =
    {
        "status_health_bar_restore", "status_health_bar", "status_mana_bar_restore",
        "status_mana_bar", "status_strength_progress", "status_dexterity_progress",
        "status_intelligence_progress", "status_melee_progress", "status_ranged_progress",
        "status_nature_magic_progress", "status_combat_magic_progress",
    };

    static readonly string[] HeaderTabTexts =
        { "text_equipment", "text_spells", "text_specialties" };

    void DrawHeaderTabs(Ds2PanelRenderer r, IconRenderer icons, TextRenderer? text,
        int vw, int vh, Ds2CharacterContext ctx)
    {
        var xf = Transform(vw, vh);
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => w.Name switch
            {
                "button_equipment_tab" => Tab == Ds2CharacterTab.Inventory,
                "button_spells_tab" => Tab == Ds2CharacterTab.SpellBook,
                "button_specialities_tab" => Tab == Ds2CharacterTab.Specialties,
                _ => false,
            },
            Visible = w => w.Name switch
            {
                "status_bar_level" => false,
                "text_equipment" or "text_spells" or "text_specialties" => false,
                "button_disband" => ctx.State.DisbandVisible,
                _ => w.Visible,
            },
            Text = w => w.Name switch
            {
                "text_character_name" => ctx.State.Name,
                "text_class_level" => ctx.State.ClassLevel,
                _ => null,
            },
            Texture = w => w.Name == "button_equipment_tab"
                && Tab != Ds2CharacterTab.Inventory
                && !string.Equals(HoverName, w.Name, StringComparison.Ordinal)
                && !string.Equals(PressedName, w.Name, StringComparison.Ordinal)
                ? "b_gui_ig_m2_bigtab-down" : null,
        };
        r.DrawDocument(icons, text, null, _tabs, vw, vh, state);
        var level = _tabs.Find("status_bar_level");
        if (level is not null)
            Ds2CharacterDraw.DrawClippedBar(r, icons, vw, vh, level, xf,
                ctx.State.LevelProgress, new Vector4(1f, 1f, 1f, level.Alpha));
        if (text is null) return;
        foreach (var name in HeaderTabTexts)
        {
            var w = _tabs.Find(name);
            if (w is null) continue;
            bool selected = name switch
            {
                "text_equipment" => Tab == Ds2CharacterTab.Inventory,
                "text_spells" => Tab == Ds2CharacterTab.SpellBook,
                _ => Tab == Ds2CharacterTab.Specialties,
            };
            Ds2CharacterDraw.DrawText(text, vw, vh, w, xf.Map(w.Rect), w.Text,
                selected ? Ds2CharacterDraw.SelectedInk : Ds2CharacterDraw.White, xf.Scale);
        }
    }

    void DrawHeaderBar(Ds2PanelRenderer r, IconRenderer icons, TextRenderer? text,
        int vw, int vh, Ds2CharacterContext ctx)
    {
        bool modelView = ctx.State.CharacterModelView;
        var state = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w => w.Name switch
            {
                "button_view_character" => !modelView,
                "text_view" => !modelView,
                "button_view_gear" => modelView,
                "text_gear" => modelView,
                "itemslot_spellbook" or "ghost_itemslot_spellbook"
                    or "flash_itemslot_spellbook" => false,
                _ => w.Visible,
            },
            Text = w => w.Name == "text_gold"
                ? ctx.State.Gold.ToString("N0", CultureInfo.InvariantCulture) : null,
        };
        r.DrawDocument(icons, text, null, _bar, vw, vh, state);
    }
}
