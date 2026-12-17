using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2CharacterTab { Inventory, SpellBook, Specialties }

internal enum Ds2SkillPage { Melee, Ranged, NatureMagic, CombatMagic }

internal enum Ds2SpellSection { Active, Autocast, Reserve }

internal enum Ds2CharacterCommand
{
    None, Close, Disband, GoldTransfer, ArrangeInventory, ShowCharacterModel,
    ShowEquipment, SelectTab, SelectSkillTab, ConfirmSkills, ResetSkills,
    TechPower, EquipmentSlot, InventoryItem, SpellSlot, EnchantmentUndo,
}

internal readonly record struct Ds2CharacterClick(
    Ds2CharacterCommand Command, string Widget = "", string? Action = null,
    string? Slot = null, int Index = -1);

/// <summary>Display strings and bar/modifier fractions pulled by the host from
/// the live actor/progression state. The panel formats nothing it cannot read
/// from GAS; game rules stay in the runtime.</summary>
internal sealed class Ds2CharacterStats
{
    public string Health { get; set; } = "";
    public string HealthMod { get; set; } = "";
    public float HealthFraction { get; set; }
    public float HealthModDelta { get; set; }
    public string Mana { get; set; } = "";
    public string ManaMod { get; set; } = "";
    public float ManaFraction { get; set; }
    public float ManaModDelta { get; set; }
    public string Strength { get; set; } = "";
    public string StrengthMod { get; set; } = "";
    public float StrengthProgress { get; set; }
    public float StrengthModDelta { get; set; }
    public string Dexterity { get; set; } = "";
    public string DexterityMod { get; set; } = "";
    public float DexterityProgress { get; set; }
    public float DexterityModDelta { get; set; }
    public string Intelligence { get; set; } = "";
    public string IntelligenceMod { get; set; } = "";
    public float IntelligenceProgress { get; set; }
    public float IntelligenceModDelta { get; set; }
    public string Melee { get; set; } = "";
    public string MeleeMod { get; set; } = "";
    public float MeleeProgress { get; set; }
    public float MeleeModDelta { get; set; }
    public string Ranged { get; set; } = "";
    public string RangedMod { get; set; } = "";
    public float RangedProgress { get; set; }
    public float RangedModDelta { get; set; }
    public string NatureMagic { get; set; } = "";
    public string NatureMagicMod { get; set; } = "";
    public float NatureMagicProgress { get; set; }
    public float NatureMagicModDelta { get; set; }
    public string CombatMagic { get; set; } = "";
    public string CombatMagicMod { get; set; } = "";
    public float CombatMagicProgress { get; set; }
    public float CombatMagicModDelta { get; set; }
    public string MinDamage { get; set; } = "";
    public string MinDamageMod { get; set; } = "";
    public float MinDamageModDelta { get; set; }
    public string MaxDamage { get; set; } = "";
    public string MaxDamageMod { get; set; } = "";
    public float MaxDamageModDelta { get; set; }
    public string Armor { get; set; } = "";
    public string ArmorMod { get; set; } = "";
    public float ArmorModDelta { get; set; }
    public string Resistances { get; set; } = "";
    public string ResistancesMod { get; set; } = "";
    public float ResistancesModDelta { get; set; }
}

/// <summary>Per-frame UI state supplied by the host. Holds no game rules.</summary>
internal sealed class Ds2CharacterState
{
    public string Name { get; set; } = "";
    public string ClassLevel { get; set; } = "";
    public long Gold { get; set; }
    public float LevelProgress { get; set; }
    public bool DisbandVisible { get; set; } = true;
    public bool CharacterModelView { get; set; }
    public bool HasSpellbook { get; set; } = true;
    public string? SpellbookTitle { get; set; }
    public Ds2SkillPage SkillPage { get; set; } = Ds2SkillPage.Melee;
    public int SkillPoints { get; set; }
    public float MeleeLevel { get; set; }
    public float RangedLevel { get; set; }
    public float NatureMagicLevel { get; set; }
    public float CombatMagicLevel { get; set; }
    public string? SkillDescription { get; set; }
    public Ds2CharacterStats Stats { get; set; } = new();

    public float SelectedSkillLevel => SkillPage switch
    {
        Ds2SkillPage.Ranged => RangedLevel,
        Ds2SkillPage.NatureMagic => NatureMagicLevel,
        Ds2SkillPage.CombatMagic => CombatMagicLevel,
        _ => MeleeLevel,
    };
}

/// <summary>Callbacks/textures the host resolves from runtime state (item
/// icons, grid footprints, spell icons, equipment icons, portraits).</summary>
internal sealed class Ds2CharacterContext
{
    public Ds2CharacterState State { get; set; } = new();
    public IReadOnlyList<SiegeFX.Core.Actors.LootEntry> Inventory { get; init; } =
        Array.Empty<SiegeFX.Core.Actors.LootEntry>();
    public Func<string, GlTexture?>? ItemIcon { get; init; }
    public Func<string, (int W, int H)>? ItemGridSize { get; init; }
    public Func<SpellTemplate, GlTexture?>? SpellIcon { get; init; }
    public Func<string, GlTexture?>? EquipmentIcon { get; init; }
    public GlTexture? PaperdollModel { get; init; }
    public IReadOnlyList<GlTexture?>? TechIcons { get; init; }
    public IReadOnlyList<GlTexture?>? EnchantmentIcons { get; init; }
    public IReadOnlyList<SpellTemplate?>? SpellSlots { get; init; }
}
