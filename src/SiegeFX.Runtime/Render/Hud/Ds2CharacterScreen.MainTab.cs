using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    void DrawInventoryTab(Ds2PanelRenderer r, IconRenderer icons, TextRenderer? text,
        int vw, int vh, Ds2CharacterContext ctx)
    {
        var xf = Transform(vw, vh);
        DrawHeaderBar(r, icons, text, vw, vh, ctx);
        var stats = ctx.State.Stats;
        var mainState = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w => IsMainWidgetVisible(w, stats),
            Text = w => StatText(stats, w.Name),
        };
        r.DrawDocument(icons, text, null, _main, vw, vh, mainState);
        foreach (var name in MainBars)
        {
            var bar = _main.Find(name);
            if (bar is null) continue;
            float frac = BarFraction(stats, name);
            Ds2CharacterDraw.DrawClippedBar(r, icons, vw, vh, bar, xf, frac,
                new Vector4(1f, 1f, 1f, bar.Alpha));
        }
        Paperdoll.Draw(r, icons, vw, vh, xf, ctx.EquipmentIcon,
            ctx.State.CharacterModelView ? ctx.PaperdollModel : null);
        if (ctx.EnchantmentIcons is not null)
        {
            for (int i = 0; i < ctx.EnchantmentIcons.Count && i < 8; i++)
            {
                var tex = ctx.EnchantmentIcons[i];
                var w = _main.Find($"window_enchantment_{i + 1}");
                if (tex is null || w is null) continue;
                Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, tex, xf.Map(w.Rect));
            }
        }
        Inventory.DrawChrome(r, icons, vw, vh);
        Inventory.DrawItems(r, icons, text, vw, vh, ctx.Inventory,
            ctx.ItemIcon, ctx.ItemGridSize);
    }

    static bool IsMainWidgetVisible(Ds2PanelWidget w, Ds2CharacterStats s)
    {
        string n = w.Name;
        if (n.StartsWith("bg_itemslot_", StringComparison.OrdinalIgnoreCase)
            || n.StartsWith("ghost_itemslot_", StringComparison.OrdinalIgnoreCase)
            || n.StartsWith("flash_itemslot_", StringComparison.OrdinalIgnoreCase)
            || n.StartsWith("itemslot_", StringComparison.OrdinalIgnoreCase)
            || n.StartsWith("window_enchantment_", StringComparison.OrdinalIgnoreCase)
            || n is "object_view_paperdoll" or "listener_paperdoll") return false;
        if (Array.IndexOf(MainBars, n) >= 0) return false;
        if (n.EndsWith("_up", StringComparison.Ordinal)
            && IsStatArrow(n[..^3], s, up: true)) return true;
        if (n.EndsWith("_down", StringComparison.Ordinal)
            && IsStatArrow(n[..^3], s, up: false)) return true;
        if (n.StartsWith("window_", StringComparison.Ordinal)
            && (n.EndsWith("_up", StringComparison.Ordinal)
                || n.EndsWith("_down", StringComparison.Ordinal))) return false;
        return w.Visible;
    }

    static bool IsStatArrow(string baseName, Ds2CharacterStats s, bool up)
    {
        float d = baseName switch
        {
            "window_health" => s.HealthModDelta,
            "window_mana" => s.ManaModDelta,
            "window_str" => s.StrengthModDelta,
            "window_dex" => s.DexterityModDelta,
            "window_int" => s.IntelligenceModDelta,
            "window_melee" => s.MeleeModDelta,
            "window_ranged" => s.RangedModDelta,
            "window_nmagic" => s.NatureMagicModDelta,
            "window_cmagic" => s.CombatMagicModDelta,
            "window_min_dmg" => s.MinDamageModDelta,
            "window_max_dmg" => s.MaxDamageModDelta,
            "window_armor" => s.ArmorModDelta,
            "window_resistances" => s.ResistancesModDelta,
            _ => 0f,
        };
        return up ? d > 0.01f : d < -0.01f;
    }

    static float BarFraction(Ds2CharacterStats s, string name) => name switch
    {
        "status_health_bar" => s.HealthFraction,
        "status_health_bar_restore" => 1f,
        "status_mana_bar" => s.ManaFraction,
        "status_mana_bar_restore" => 1f,
        "status_strength_progress" => s.StrengthProgress,
        "status_dexterity_progress" => s.DexterityProgress,
        "status_intelligence_progress" => s.IntelligenceProgress,
        "status_melee_progress" => s.MeleeProgress,
        "status_ranged_progress" => s.RangedProgress,
        "status_nature_magic_progress" => s.NatureMagicProgress,
        "status_combat_magic_progress" => s.CombatMagicProgress,
        _ => 0f,
    };

    static string? StatText(Ds2CharacterStats s, string name) => name switch
    {
        "text_health_value" => s.Health,
        "text_health_mod" => s.HealthMod,
        "text_mana_value" => s.Mana,
        "text_mana_mod" => s.ManaMod,
        "text_strength_value" => s.Strength,
        "text_str_mod" => s.StrengthMod,
        "text_dexterity_value" => s.Dexterity,
        "text_dex_mod" => s.DexterityMod,
        "text_intelligence_value" => s.Intelligence,
        "text_int_mod" => s.IntelligenceMod,
        "text_melee_value" => s.Melee,
        "text_melee_mod" => s.MeleeMod,
        "text_ranged_value" => s.Ranged,
        "text_ranged_mod" => s.RangedMod,
        "text_nature_magic_value" => s.NatureMagic,
        "text_nmagic_mod" => s.NatureMagicMod,
        "text_combat_magic_value" => s.CombatMagic,
        "text_cmagic_mod" => s.CombatMagicMod,
        "text_min_damage_value" => s.MinDamage,
        "text_min_dmg_mod" => s.MinDamageMod,
        "text_max_damage_value" => s.MaxDamage,
        "text_max_dmg_mod" => s.MaxDamageMod,
        "text_armor_value" => s.Armor,
        "text_armor_mod" => s.ArmorMod,
        "text_resistances_value" => s.Resistances,
        "text_resistances_mod" => s.ResistancesMod,
        _ => null,
    };
}
