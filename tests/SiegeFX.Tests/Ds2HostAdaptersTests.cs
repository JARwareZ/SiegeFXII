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
        Assert.False(QuestLogPanel.IsSecondaryQuest(new QuestEntry { Key = "quest_edgaar_basement" }));
        Assert.True(QuestLogPanel.IsSecondaryQuest(new QuestEntry { Key = "quest_side_quest" }));
    }

    [Fact]
    public void BuildsDs2DialogueSnapshotAndSharesAcceptRules()
    {
        var panel = new DialoguePanel();
        var conv = new ConversationDef
        {
            Key = "test",
            Nodes = new[]
            {
                new DialogueNode { Order = 0, Text = "Hello.", Choice = "more" },
                new DialogueNode
                {
                    Order = 1, Text = "Join me?", Choice = "potential_member",
                    IsQuestDialog = true, ActivateQuest = "quest_join",
                },
            },
        };
        panel.Open("Spear", conv);
        var first = Ds2HostAdapters.BuildDialogueState(panel, soundOff: true);
        Assert.Equal("Spear", first.SpeakerName);
        Assert.Equal("Hello.", first.Body);
        Assert.True(first.ShowMore);
        Assert.False(first.ShowEnd);
        Assert.Empty(first.Replies);
        Assert.True(first.SoundOff);

        panel.AdvanceFromUi();
        var fork = Ds2HostAdapters.BuildDialogueState(panel);
        Assert.Equal(new[] { "Accept", "Decline" }, fork.Replies);
        Assert.False(fork.ShowMore);
        Assert.True(panel.VisibleNode!.IsRecruitOffer);

        panel.AcceptNode();
        Assert.False(panel.IsOpen);
        Assert.Equal("quest_join", panel.ConsumePendingQuestActivation());
        Assert.True(panel.ConsumePendingRecruit());
    }
}
