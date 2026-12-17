using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2PartyLayoutTests
{
    const string AwpRows = """
        [t:interface,n:character_awp]
        {
            [t:window,n:window_main_panel_2]
            {
                group = character_2;
                rect = 0,96,88,194;
                texture = b_gui_ig_m_awp2_panel;
            }
            [t:status_bar,n:awp_status_health_2]
            {
                group = character_2;
                dynamic_edge = right;
                rect = 7,161,84,172;
                texture = b_gui_ig_m_awp2_panel;
            }
            [t:radio_button,n:button_slot_4_3]
            {
                group = character_3,qs_set_4_3;
                rect = 171,279,203,326;
            }
            [t:window,n:window_tombstone_2]
            {
                group = character_2;
                rect = 13,113,45,145;
                texture = b_gui_ig_mnu_tombstone;
            }
            [t:window,n:shared_global]
            {
                group = character_1,character_2;
                rect = 0,0,1,1;
            }
        }
        """;

    static Ds2UiWidget Find(string gas, string name) =>
        Ds2UiDocument.Parse(gas).Widgets.Single(w => w.Name == name);

    [Fact]
    public void RowOwnershipUsesAuthoredCharacterGroups()
    {
        var health = Find(AwpRows, "awp_status_health_2");
        Assert.True(Ds2PartyLayout.TryGetRow(health, out int row));
        Assert.Equal(2, row);
        Assert.True(Ds2PartyLayout.IsRowWidget(health, 2));
        Assert.False(Ds2PartyLayout.IsRowWidget(health, 1));

        var shared = Find(AwpRows, "shared_global");
        Assert.False(Ds2PartyLayout.TryGetRow(shared, out _));
        Assert.False(Ds2PartyLayout.IsRowWidget(shared, 1));
    }

    [Fact]
    public void SlotNameCarriesSlotAndRowIndices()
    {
        Assert.True(Ds2PartyLayout.TrySlotIndex("button_slot_4_3", out int slot));
        Assert.Equal(3, slot);
        Assert.True(Ds2PartyLayout.TrySlotIndex("button_slot_1_1", out slot));
        Assert.Equal(0, slot);
        Assert.False(Ds2PartyLayout.TrySlotIndex("button_slot_5_1", out _));
        Assert.False(Ds2PartyLayout.TrySlotIndex("button_slot_x_1", out _));
    }

    [Fact]
    public void StateOverlaysFollowMemberCondition()
    {
        var dead = Find(AwpRows, "window_tombstone_2");
        var healthy = new Ds2PartyMember(null, 0.8f, 0.5f, 0f, 0,
            null, null, null, null, false, false, false, false);
        Assert.False(Ds2PartyLayout.StateOverlayVisible(dead, 2, healthy));
        Assert.True(Ds2PartyLayout.StateOverlayVisible(dead, 2, healthy with { Dead = true }));
        Assert.Null(Ds2PartyLayout.StateOverlayVisible(
            Find(AwpRows, "awp_status_health_2"), 2, healthy));
    }

    [Fact]
    public void HiddenChromeAndStatusBarKeysMatchGasNames()
    {
        Assert.True(Ds2PartyLayout.IsHiddenAwpChrome(
            new Ds2UiWidget { Name = "window_enchantment_2_1" }));
        Assert.False(Ds2PartyLayout.IsHiddenAwpChrome(Find(AwpRows, "awp_status_health_2")));
        Assert.Equal("health_bar_4", Ds2PartyLayout.HealthBarName(4));
        Assert.Equal("mana_bar_4", Ds2PartyLayout.ManaBarName(4));
        Assert.Equal("health_bar_enemy", Ds2PartyLayout.HealthBarName(9));
        Assert.Equal("mana_bar_enemy", Ds2PartyLayout.ManaBarName(0));
    }

    [Fact]
    public void EnemyBordersScaleWithAuthoredTiers()
    {
        Assert.Equal("enemy_border_1", Ds2PartyLayout.EnemyBorderName(20f));
        Assert.Equal("enemy_border_2", Ds2PartyLayout.EnemyBorderName(90f));
        Assert.Equal("enemy_border_3", Ds2PartyLayout.EnemyBorderName(200f));
        Assert.Equal("enemy_border_4", Ds2PartyLayout.EnemyBorderName(500f));
        Assert.Equal("enemy_border_5", Ds2PartyLayout.EnemyBorderName(1200f));
    }

    [Fact]
    public void ChapterLabelsAndCardRectStayOnScreen()
    {
        Assert.Equal("Chapter 23", Ds2PartyLayout.ChapterLabel("chapter_23"));
        Assert.Equal("siege beach", Ds2PartyLayout.ChapterLabel("siege_beach"));
        Assert.Equal(1.5f, Ds2PartyLayout.HudScale640(1280, 720), 4);
        var rect = Ds2PartyLayout.CardRect(1000, 600, 420, 120, 14f, 990, 590);
        Assert.True(rect.X0 >= 4 && rect.Y0 >= 4);
        Assert.True(rect.X1 <= 996 && rect.Y1 <= 596);
        Assert.Equal(420 + 28, rect.Width, 2);
    }
}
