using System.Text;

namespace SiegeFX.Tests;

internal static partial class Ds2CharacterFixtures
{
    internal static readonly string SkillsTab = """
        [t:interface,n:character_skills_tab]
        {
            [t:button,n:button_confirm] { rect = 249,497,338,538; texture = b_goldbtn; [messages] { onbuttonpress = call(OnPurchase$()); } [t:text,n:text_confirm] { rect = 268,510,338,538; justify = center; text = "Confirm"; } }
            [t:button,n:button_reset] { rect = 393,497,485,540; texture = b_goldbtn; [messages] { onbuttonpress = call(OnReset$()); } [t:text,n:text_reset] { rect = 421,511,485,540; justify = center; text = "Reset"; } }
            [t:button,n:button_tech_1] { rect = 229,182,261,214; [messages] { onlbuttondown = call(OnTechPickup$(0)); } }
            [t:tab,n:tab_melee] { rect = 201,93,287,143; texture = b_skill_down; [messages] { oncheck = call(OnSwitchMelee$) & loadtexture(b_skill_up); onrollover = loadtexture(b_skill_over); } [t:text_box,n:text_melee] { rect = 216,100,275,131; justify = center; text = "Melee"; } }
            [t:tab,n:tab_ranged] { rect = 282,93,368,143; texture = b_skill_down; [messages] { oncheck = call(OnSwitchRanged$) & loadtexture(b_skill_up); onrollover = loadtexture(b_skill_over); } [t:text_box,n:text_ranged] { rect = 295,100,359,131; justify = center; text = "Ranged"; } }
            [t:tab,n:tab_cmagic] { rect = 363,93,449,143; texture = b_skill_down; [messages] { oncheck = call(OnSwitchCombat$) & loadtexture(b_skill_up); onrollover = loadtexture(b_skill_over); } [t:text_box,n:text_combat_magic] { rect = 374,103,441,131; justify = center; text = "Combat Magic"; } }
            [t:tab,n:tab_nmagic] { rect = 444,93,530,143; texture = b_skill_down; [messages] { oncheck = call(OnSwitchNature$) & loadtexture(b_skill_up); onrollover = loadtexture(b_skill_over); } [t:text_box,n:text_nature_magic] { rect = 455,103,522,131; justify = center; text = "Nature Magic"; } }
            [t:text,n:text_points] { rect = 353,506,380,526; justify = center; text = "99"; }
            [t:text,n:text_powers_melee] { rect = 243,141,488,164; justify = center; text = "Melee Powers"; }
            [t:text,n:text_powers_ranged] { rect = 243,141,488,164; justify = center; text = "Ranged Powers"; }
            [t:text,n:text_skills_melee] { rect = 265,234,465,257; justify = center; text = "Melee Skills"; }
            [t:text,n:text_skills_ranged] { rect = 265,234,465,257; justify = center; text = "Ranged Skills"; }
            [t:text,n:text_level_1] { rect = 205,253,271,270; justify = center; text = "Level 1"; }
            [t:text,n:text_level_5] { rect = 270,253,333,270; justify = center; text = "Level 5"; }
            [t:window,n:window_level_1_bg] { rect = 206,253,270,270; texture = b_lvlbg; }
            [t:window,n:window_level_1] { rect = 208,255,270,269; texture = b_lvlgreen; }
            [t:window,n:window_level_5_bg] { rect = 270,253,334,270; texture = b_lvlbg; }
            [t:window,n:window_level_5] { rect = 272,255,334,269; texture = b_lvlgreen; }
        }
        """;

    internal static readonly string SpellBookTab = BuildSpellBook();

    static string BuildSpellBook()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[t:interface,n:character_spellbook_tab] {");
        sb.AppendLine("[t:edit_box,n:edit_spellbook] { rect = 230,134,338,154; text = \"Spell Book\"; font_type = b_font; }");
        for (int i = 1; i <= 10; i++)
        {
            int y = i <= 4 ? 187 + (i - 1) * 30 : i <= 6 ? 334 + (i - 5) * 30 : 419 + (i - 7) * 31;
            sb.AppendLine($"[t:window,n:spell_icon_select_{i}] {{ rect = 205,{y},233,{y + 28}; texture = b_spells; uvcoords = 0.386719,0.859375,0.496094,0.96875; }}");
            sb.AppendLine($"[t:itemslot,n:spell_item_{i}] {{ rect = 205,{y},233,{y + 28}; slot_type = spell; }}");
            sb.AppendLine($"[t:infoslot,n:spell_slot_{i}] {{ rect = 205,{y},362,{y + 28}; slot_type = scroll; }}");
            sb.AppendLine($"[t:window,n:spell_slot_select_{i}] {{ rect = 236,{y},362,{y + 28}; texture = b_spells; uvcoords = 0.507813,0.855469,1,0.964844; }}");
            sb.AppendLine($"[t:text_box,n:text_box_spell_{i}] {{ rect = 236,{y},362,{y + 28}; justify = center; font_type = b_font; }}");
        }
        sb.AppendLine("[t:text,n:text_spell_active] { rect = 215,164,353,182; text = \"Active Spells\"; }");
        sb.AppendLine("[t:text,n:text_spell_autocast] { rect = 215,311,353,327; text = \"Autocast Spells\"; }");
        sb.AppendLine("[t:text,n:text_spell_reserve] { rect = 215,397,353,413; text = \"Reserve Spells\"; }");
        sb.AppendLine("[t:window,n:window_spellbook_disable] { rect = 204,158,363,550; texture = b_disable; alpha = 0.85; [t:text_box,n:text_no_book] { rect = 204,305,364,356; justify = center; text = \"No Book Equipped\"; } }");
        sb.AppendLine("}");
        return sb.ToString();
    }

}
