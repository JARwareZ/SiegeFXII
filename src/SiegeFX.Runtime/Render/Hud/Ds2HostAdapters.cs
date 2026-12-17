using System.Globalization;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Pure state/input mappings between RenderHost runtime state and
/// the DS2 screen adapters. No game rules live here; the host mutates state
/// through its existing inventory, spellbook, dialogue and vendor paths.</summary>
internal static class Ds2HostAdapters
{
    public static string FormatVital(float current, float max) =>
        $"{MathF.Round(current).ToString("0", CultureInfo.InvariantCulture)}/" +
        $"{MathF.Round(max).ToString("0", CultureInfo.InvariantCulture)}";

    public static Ds2CharacterStats BuildCharacterStats(
        ActorStats stats, float currentLife, float currentMana,
        ActorStats attack, PlayerProgression? progression, int armor)
    {
        int skill(SkillKind kind, float fallback) => progression is not null
            ? progression.SkillLevel(kind) : Math.Max(1, (int)MathF.Round(fallback));
        float progress(SkillKind kind) => progression?.SkillProgressFraction(kind) ?? 0f;
        var result = new Ds2CharacterStats
        {
            Health = FormatVital(currentLife, stats.MaxLife),
            HealthFraction = stats.MaxLife > 0f ? currentLife / stats.MaxLife : 0f,
            Mana = FormatVital(currentMana, stats.MaxMana),
            ManaFraction = stats.MaxMana > 0f ? currentMana / stats.MaxMana : 0f,
            Strength = MathF.Round(stats.Strength).ToString("0", CultureInfo.InvariantCulture),
            Dexterity = MathF.Round(stats.Dexterity).ToString("0", CultureInfo.InvariantCulture),
            Intelligence = MathF.Round(stats.Intelligence).ToString("0", CultureInfo.InvariantCulture),
            Melee = skill(SkillKind.Melee, stats.MeleeSkill).ToString(CultureInfo.InvariantCulture),
            Ranged = skill(SkillKind.Ranged, stats.RangedSkill).ToString(CultureInfo.InvariantCulture),
            NatureMagic = skill(SkillKind.NatureMagic, stats.NatureMagicSkill).ToString(CultureInfo.InvariantCulture),
            CombatMagic = skill(SkillKind.CombatMagic, stats.CombatMagicSkill).ToString(CultureInfo.InvariantCulture),
            MeleeProgress = progress(SkillKind.Melee),
            RangedProgress = progress(SkillKind.Ranged),
            NatureMagicProgress = progress(SkillKind.NatureMagic),
            CombatMagicProgress = progress(SkillKind.CombatMagic),
            MinDamage = MathF.Round(attack.DamageMin).ToString("0", CultureInfo.InvariantCulture),
            MaxDamage = MathF.Round(attack.DamageMax).ToString("0", CultureInfo.InvariantCulture),
            Armor = armor.ToString(CultureInfo.InvariantCulture),
        };
        return result;
    }

    public static Ds2CharacterState BuildCharacterState(string name, string classLevel,
        long gold, float levelProgress, ActorStats stats, float currentLife,
        float currentMana, ActorStats attack, PlayerProgression? progression, int armor,
        Ds2SkillPage skillPage = Ds2SkillPage.Melee)
    {
        return new Ds2CharacterState
        {
            Name = name,
            ClassLevel = classLevel,
            Gold = gold,
            LevelProgress = Math.Clamp(levelProgress, 0f, 1f),
            SkillPage = skillPage,
            MeleeLevel = progression?.SkillLevel(SkillKind.Melee) ?? stats.MeleeSkill,
            RangedLevel = progression?.SkillLevel(SkillKind.Ranged) ?? stats.RangedSkill,
            NatureMagicLevel = progression?.SkillLevel(SkillKind.NatureMagic) ?? stats.NatureMagicSkill,
            CombatMagicLevel = progression?.SkillLevel(SkillKind.CombatMagic) ?? stats.CombatMagicSkill,
            SkillPoints = 0,
            Stats = BuildCharacterStats(stats, currentLife, currentMana, attack, progression, armor),
        };
    }

    /// <summary>DS2 paperdoll widget keys mapped to the existing DS1
    /// paperdoll slot names (click rules) and es_* equipment tags.</summary>
    public static string? Ds1PaperdollSlotFor(string ds2Slot) => ds2Slot.ToLowerInvariant() switch
    {
        "helmet" => "helmet",
        "armor" => "armor",
        "gauntlets" => "gauntlets",
        "boots" => "boots",
        "amulet" => "amulet",
        "hand_1" => "melee",
        "hand_2" => "shield",
        "spellbook" => "spellbook",
        "ring_1" => "ring1",
        "ring_2" => "ring2",
        "ring_3" => "ring3",
        "ring_4" => "ring4",
        _ => null,
    };

    public static string? EsTagFor(string ds2Slot) => Ds1PaperdollSlotFor(ds2Slot) switch
    {
        "helmet" => "es_head",
        "armor" => "es_chest",
        "gauntlets" => "es_forearms",
        "boots" => "es_feet",
        "amulet" => "es_amulet",
        "melee" => "es_weapon_hand",
        "shield" => "es_shield_hand",
        "spellbook" => "es_spellbook",
        "ring1" => "es_ring_1",
        "ring2" => "es_ring_2",
        "ring3" => "es_ring_3",
        "ring4" => "es_ring_4",
        _ => null,
    };

    /// <summary>The ten authored DS2 spellbook rows filled from the existing
    /// active slots and placed rows (Primary, Secondary, then Placed[0..7]).</summary>
    public static IReadOnlyList<SpellTemplate?> BuildSpellSlots(PlayerSpellbook? book)
    {
        var slots = new SpellTemplate?[Ds2SpellBookPanel.SlotCount];
        if (book is null) return slots;
        slots[0] = book.Primary;
        slots[1] = book.Secondary;
        for (int i = 2; i < slots.Length && i - 2 < book.PlacedCount; i++)
            slots[i] = book.Placed[i - 2];
        return slots;
    }

    /// <summary>Build the DS2 dialogue snapshot from the existing DS1
    /// dialogue tree node without changing any host rule.</summary>
    public static Ds2DialogueState BuildDialogueState(DialoguePanel panel,
        bool soundOff = false, string? portraitTexture = null,
        string? replyPortraitTexture = null)
    {
        var node = panel.VisibleNode;
        bool fork = node is { IsChoiceFork: true };
        bool last = panel.IsLastNode;
        var replies = fork
            ? (IReadOnlyList<string>)new[] { "Accept", "Decline" }
            : Array.Empty<string>();
        return new Ds2DialogueState
        {
            SpeakerName = panel.SpeakerName,
            Body = node?.Text ?? "",
            Replies = replies,
            ShowMore = !fork && !last,
            ShowEnd = !fork && last,
            ShowReplay = false,
            ShowStop = false,
            ShowOptions = true,
            SoundOff = soundOff,
            PortraitTexture = portraitTexture,
            ReplyPortraitTexture = replyPortraitTexture,
        };
    }

    /// <summary>Map a DS2 spellbook row back to the existing DS1 slot kind
    /// for drag/drop: 0=Active1, 1=Active2, the rest Placed[i-2].</summary>
    public static (SpellBookPanel.SlotKind Kind, int Index) Ds1SpellSlotFor(int ds2Slot) =>
        ds2Slot switch
        {
            0 => (SpellBookPanel.SlotKind.Active1, 0),
            1 => (SpellBookPanel.SlotKind.Active2, 0),
            _ => (SpellBookPanel.SlotKind.Placed, Math.Max(0, Math.Min(9, ds2Slot - 2))),
        };
}
