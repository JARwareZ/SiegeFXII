using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2HostAdaptersTests
{
    static ActorStats Stats() => new(
        MaxLife: 120f, MaxMana: 60f, DamageMin: 4f, DamageMax: 9f,
        Defense: 3f, AttackRange: 2f, WalkSpeed: 4f, ExperienceValue: 10,
        Strength: 14f, Dexterity: 12f, Intelligence: 16f)
    {
        MeleeSkill = 3f, RangedSkill = 2f, CombatMagicSkill = 5f, NatureMagicSkill = 4f,
    };

    [Fact]
    public void BuildsDs2CharacterStateFromRuntimeSnapshot()
    {
        var stats = Stats();
        var state = Ds2HostAdapters.BuildCharacterState(
            "Ayla", "Battle Mage, Level 7", 1234, 0.25f, stats,
            currentLife: 90f, currentMana: 30f, attack: stats with { DamageMin = 11f, DamageMax = 17f },
            progression: null, armor: 22, skillPage: Ds2SkillPage.Ranged);
        Assert.Equal("Ayla", state.Name);
        Assert.Equal("Battle Mage, Level 7", state.ClassLevel);
        Assert.Equal(1234, state.Gold);
        Assert.Equal(0.25f, state.LevelProgress, 4);
        Assert.Equal(Ds2SkillPage.Ranged, state.SkillPage);
        Assert.Equal(2f, state.SelectedSkillLevel, 3);
        Assert.Equal("90/120", state.Stats.Health);
        Assert.Equal(0.75f, state.Stats.HealthFraction, 3);
        Assert.Equal("30/60", state.Stats.Mana);
        Assert.Equal(0.5f, state.Stats.ManaFraction, 3);
        Assert.Equal("14", state.Stats.Strength);
        Assert.Equal("11", state.Stats.MinDamage);
        Assert.Equal("17", state.Stats.MaxDamage);
        Assert.Equal("22", state.Stats.Armor);
        Assert.Equal("3", state.Stats.Melee);
        Assert.Equal("5", state.Stats.CombatMagic);
    }

    [Fact]
    public void MapsDs2EquipmentAndSpellSlotsToExistingHostKeys()
    {
        Assert.Equal("helmet", Ds2HostAdapters.Ds1PaperdollSlotFor("helmet"));
        Assert.Equal("melee", Ds2HostAdapters.Ds1PaperdollSlotFor("hand_1"));
        Assert.Equal("shield", Ds2HostAdapters.Ds1PaperdollSlotFor("hand_2"));
        Assert.Equal("ring3", Ds2HostAdapters.Ds1PaperdollSlotFor("ring_3"));
        Assert.Null(Ds2HostAdapters.Ds1PaperdollSlotFor("unknown"));
        Assert.Equal("es_weapon_hand", Ds2HostAdapters.EsTagFor("hand_1"));
        Assert.Equal("es_shield_hand", Ds2HostAdapters.EsTagFor("hand_2"));
        Assert.Equal((SpellBookPanel.SlotKind.Active1, 0),
            Ds2HostAdapters.Ds1SpellSlotFor(0));
        Assert.Equal((SpellBookPanel.SlotKind.Active2, 0),
            Ds2HostAdapters.Ds1SpellSlotFor(1));
        Assert.Equal((SpellBookPanel.SlotKind.Placed, 5),
            Ds2HostAdapters.Ds1SpellSlotFor(7));
        Assert.Equal(10, Ds2HostAdapters.BuildSpellSlots(null).Count);
    }
}
