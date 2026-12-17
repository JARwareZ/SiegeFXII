using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static partial class Ds2CharacterFixtures
{
    internal const string HeaderTabs = """
        [t:interface,n:character_header_tabs]
        {
            [t:button,n:button_close] { rect = 489,10,521,42; texture = b_close; [messages] { onbuttonpress = notify(close_character_panel); onrollover = loadtexture(b_close_over); } }
            [t:button,n:button_disband] { rect = 212,10,244,42; texture = b_disband; [messages] { onbuttonpress = call(ButtonDisband$()); } }
            [t:tab,n:button_equipment_tab]
            {
                rect = 203,49,312,93; texture = b_tab_down;
                [messages] { oncheck = notify(select_inventory_tab) & loadtexture(b_tab_up); onrollover = loadtexture(b_tab_over); }
                [t:text_box,n:text_equipment] { rect = 214,54,301,86; text = "Inventory"; }
            }
            [t:tab,n:button_spells_tab]
            {
                rect = 311,49,420,93; texture = b_tab_down;
                [messages] { oncheck = loadtexture(b_tab_up) & notify(select_spellbook_tab); onrollover = loadtexture(b_tab_over); }
                [t:text_box,n:text_spells] { rect = 315,54,415,86; text = "Spell Book"; }
            }
            [t:tab,n:button_specialities_tab]
            {
                rect = 419,49,528,93; texture = b_tab_down;
                [messages] { oncheck = loadtexture(b_tab_up) & notify(select_skills_tab); onrollover = loadtexture(b_tab_over); }
                [t:text_box,n:text_specialties] { rect = 424,54,523,86; text = "Specialties"; }
            }
            [t:status_bar,n:status_bar_level] { rect = 257,29,477,45; texture = b_level; }
            [t:text,n:text_character_name] { rect = 252,5,475,23; text = "Character Name"; }
            [t:text_box,n:text_class_level] { rect = 256,30,479,46; text = "Class, Level 0"; }
        }
        """;

    internal const string HeaderBar = """
        [t:interface,n:character_header_bar]
        {
            [t:button,n:button_gold] { rect = 465,97,497,129; texture = b_gold; [messages] { onbuttonpress = notify(gold_transfer); onrollover = loadtexture(b_gold_over); } }
            [t:button,n:button_sort] { rect = 500,102,524,126; texture = b_sort; uvcoords = 0,0.25,0.75,1; [messages] { onbuttonpress = notify(arrange_inventory); onrollover = loadtexture(b_sort_over); } }
            [t:button,n:button_view_character] { rect = 289,101,358,123; texture = b_view; [messages] { onbuttonpress = call(ShowCharacterModel$()); } [t:text,n:text_view] { rect = 292,105,354,120; text = "View"; } }
            [t:button,n:button_view_gear] { rect = 289,101,358,123; texture = b_gear; visible = false; [messages] { onbuttonpress = call(HideCharacterModel$()); } [t:text,n:text_gear] { rect = 292,105,354,120; text = "Gear"; visible = false; } }
            [t:window,n:ghost_itemslot_spellbook] { rect = 216,98,280,130; texture = b_spellbook; }
            [t:itemslot,n:itemslot_spellbook] { rect = 213,98,277,126; slot_type = spellbook; }
            [t:text,n:text_gold] { rect = 368,103,465,120; text = "999,999,999"; }
            [t:window,n:window_equipment_bg_1] { rect = 201,91,366,131; texture = b_bg; }
        }
        """;

    internal const string MainTab = """
        [t:interface,n:character_main_tab]
        {
            [t:window,n:bg_itemslot_helmet] { rect = 258,132,309,184; texture = b_pdoll; uvcoords = 0.398438,0.59375,0.796875,1; }
            [t:window,n:ghost_itemslot_helmet] { rect = 258,132,309,184; texture = b_ghost; uvcoords = 0.398438,0.59375,0.796875,1; }
            [t:itemslot,n:itemslot_helmet] { rect = 262,135,305,180; slot_type = helmet; }
            [t:window,n:bg_itemslot_hand_1] { rect = 207,132,258,232; texture = b_pdoll; uvcoords = 0,0.21875,0.398438,1; }
            [t:window,n:ghost_itemslot_hand_1] { rect = 207,132,258,232; texture = b_ghost; uvcoords = 0,0.21875,0.398438,1; }
            [t:itemslot,n:itemslot_hand_1] { rect = 210,134,254,228; slot_type = hand; }
            [t:window,n:object_view_paperdoll] { rect = 205,132,362,286; }
            [t:status_bar,n:status_health_bar] { rect = 209,287,360,303; texture = b_health; uvcoords = 0,0,32,1; wrap_mode = tiled; }
            [t:status_bar,n:status_health_bar_restore] { rect = 209,287,360,303; texture = b_health; uvcoords = 0,0,32,1; wrap_mode = tiled; alpha = 0.4; }
            [t:status_bar,n:status_strength_progress] { rect = 205,334,364,350; texture = b_progress; }
            [t:text,n:text_health_value] { rect = 293,290,358,303; justify = right; text = "9999/9999"; }
            [t:text,n:text_strength_value] { rect = 334,334,362,350; justify = right; text = "9999"; }
            [t:window,n:window_str_up] { rect = 322,334,338,350; texture = b_arrow_up; }
            [t:window,n:window_str_down] { rect = 322,334,338,350; texture = b_arrow_down; }
            [t:window,n:window_enchantment_1] { rect = 208,137,240,169; }
            [t:window,n:window_equipment_bg_2] { rect = 201,245,366,501; texture = b_bg; }
        }
        """;

    internal const string Inventory = """
        [t:interface,n:character_inventory]
        {
            [t:window,n:window_inv_bg_1] { rect = 363,129,457,258; texture = b_inv1; uvcoords = 0.632813,0,1,0.503906; }
            [t:window,n:window_inv_bg_2] { rect = 457,129,532,258; texture = b_inv2; uvcoords = 0,0,0.585938,0.503906; }
        }
        """;

    internal const string Grids = """
        [t:interface,n:character_grids]
        {
            [t:gridbox,n:gridbox_5x13]
            {
                border_padding = 10; box_height = 32; box_width = 32; columns = 5; rows = 13;
                rect = 366,132,526,548; visible = false;
            }
        }
        """;

    internal const string Positions = """
        [paperdoll_positions]
        {
            [t:res_pos,n:resolution_1] { width = 640; height = 480; x = -0.469; y = -0.7; distance = 6.3; store_offset = 0.1; }
            [t:res_pos,n:resolution_2] { width = 800; height = 600; x = -0.575; y = -0.397; distance = 7.1; store_offset = 0.1; }
        }
        """;

    internal static Ds2PanelLibrary CreateLibrary() => Ds2PanelLibrary.FromSources(new[]
        { HeaderTabs, HeaderBar, MainTab, Inventory, SkillsTab, SpellBookTab, Grids, Positions });

    internal static string? Load(string path) => path switch
    {
        Ds2CharacterScreen.HeaderTabsPath => HeaderTabs,
        Ds2CharacterScreen.HeaderBarPath => HeaderBar,
        Ds2CharacterScreen.MainTabPath => MainTab,
        Ds2CharacterScreen.InventoryPath => Inventory,
        Ds2CharacterScreen.SkillsTabPath => SkillsTab,
        Ds2CharacterScreen.SpellBookTabPath => SpellBookTab,
        Ds2CharacterScreen.GridsPath => Grids,
        Ds2CharacterScreen.PaperdollPositionsPath => Positions,
        _ => null,
    };

    internal static Ds2CharacterScreen CreateScreen() => new(CreateLibrary(), Load);
}
