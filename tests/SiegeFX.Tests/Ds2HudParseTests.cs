using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2HudParseTests
{
    const string Sample = """
        [t:interface,n:data_bar]
        {
            [t:button,n:button_health_bg]
            {
                i draw_order = 25;
                b is_bottom_anchor = true;
                i bottom_anchor = 33;
                i right_anchor = 256;
                rect = 54,567,86,599;
                texture = b_gui_ig_m_menubtn-up;
                [t:button,n:button_health_potions]
                {
                    i draw_order = 28;
                    rect = 54,566,86,598;
                    texture = b_gui_ig_m_bb_icon-health-up;
                    [messages]
                    {
                        onlbuttondown = loadtexture(b_gui_ig_m_bb_icon-health-down);
                        onrollover = loadtexture(b_gui_ig_m_bb_icon-health-over);
                    }
                }
                [messages]
                {
                    onbuttonpress = notify(drink_health_potions);
                    onrollover = loadtexture(b_gui_ig_m_menubtn-over);
                }
            }
            [t:checkbox,n:button_item_labels]
            {
                rect = 186,567,218,599;
                texture = b_gui_ig_m_bb_item-level-up02;
                [messages]
                {
                    oncheck = notify(labels_on) & loadtexture(b_gui_ig_m_bb_item-level-up);
                    onuncheck = notify(labels_off) & loadtexture(b_gui_ig_m_bb_item-level-up02);
                    onrollover = loadtexture(b_gui_ig_m_bb_item-level-over02);
                    onrolloverchecked = loadtexture(b_gui_ig_m_bb_item-level-over);
                    onlbuttondownchecked = loadtexture(b_gui_ig_m_bb_item-level-down);
                }
            }
            [t:status_bar,n:awp_status_health_1]
            {
                i draw_order = 18;
                dynamic_edge = right;
                group = character_1;
                rect = 7,67,84,78;
                f alpha = 0.400000;
                texture = b_gui_ig_m_awp2_panel;
                uvcoords = 0.046875,0.140625,0.648437,0.226563;
            }
            [t:window,n:hidden_widget]
            {
                rect = 1,1,2,2;
                b visible = false;
                [t:window,n:hidden_child]
                {
                    rect = 1,1,2,2;
                    texture = never;
                }
            }
            [t:itemslot,n:awp_itemslot_portrait_1]
            {
                rect = 6,14,51,59;
                slot_type = picture;
                [messages]
                {
                    onbuttonpress = notify(character);
                }
            }
            [t:window,n:status_bar]
            {
                rect = 200,563,600,600;
                b stretch_x = true;
                wrap_mode = tiled;
                texture = b_gui_ig_m_bb_bottomplate;
                uvcoords = 0.0,0.0,1.519531,0.289063;
            }
        }
        """;

    [Fact]
    public void ParsesAnchorsVisibilityAndVisibilityInheritance()
    {
        var doc = Ds2UiDocument.Parse(Sample);
        var bg = doc.Widgets.Single(w => w.Name == "button_health_bg");
        Assert.True(bg.Visible);
        Assert.Equal(33, bg.BottomAnchor);
        Assert.Equal(256, bg.RightAnchor);
        var child = doc.Widgets.Single(w => w.Name == "button_health_potions");
        Assert.Equal("button_health_bg", child.ParentName);
        var hidden = doc.Widgets.Single(w => w.Name == "hidden_widget");
        Assert.False(hidden.Visible);
        Assert.False(doc.Widgets.Single(w => w.Name == "hidden_child").Visible);
        var status = doc.Widgets.Single(w => w.Name == "status_bar");
        Assert.True(status.StretchX);
        Assert.True(status.TileUv);
        Assert.Equal(1.519531f, status.Uv!.Value.X1, 5);
    }

    [Fact]
    public void ParsesStatusBarItemslotCheckboxAndMessages()
    {
        var doc = Ds2UiDocument.Parse(Sample);
        var bar = doc.Widgets.Single(w => w.Name == "awp_status_health_1");
        Assert.Equal(Ds2UiWidgetKind.StatusBar, bar.Kind);
        Assert.Equal("right", bar.DynamicEdge);
        Assert.Equal(0.4f, bar.Alpha, 5);
        Assert.True(bar.HasGroup("character_1"));
        Assert.False(bar.HasGroup("character_2"));
        var slot = doc.Widgets.Single(w => w.Name == "awp_itemslot_portrait_1");
        Assert.Equal(Ds2UiWidgetKind.Itemslot, slot.Kind);
        Assert.Equal("picture", slot.SlotType);
        Assert.Equal("character", slot.Action);
        var labels = doc.Widgets.Single(w => w.Name == "button_item_labels");
        Assert.Equal(Ds2UiWidgetKind.Checkbox, labels.Kind);
        Assert.Equal("labels_on", labels.CheckAction);
        Assert.Equal("labels_off", labels.UncheckAction);
        Assert.Equal("b_gui_ig_m_bb_item-level-up", labels.CheckedTexture);
        Assert.Equal("b_gui_ig_m_bb_item-level-over", labels.CheckedHoverTexture);
        Assert.Equal("b_gui_ig_m_bb_item-level-down", labels.CheckedDownTexture);
        Assert.Equal("b_gui_ig_m_bb_item-level-over02", labels.HoverTexture);
        Assert.Contains("oncheck", labels.Messages.Keys);
        var bg = doc.Widgets.Single(w => w.Name == "button_health_bg");
        Assert.Contains("onbuttonpress", bg.Messages.Keys);
    }
}
