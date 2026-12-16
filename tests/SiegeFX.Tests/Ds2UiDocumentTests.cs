using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2UiDocumentTests
{
    const string Sample = """
        [t:interface,n:main_menu]
        {
            skrit = [[ owner = GUInterface; ]];
            [t:window,n:window_main_bg]
            {
                i draw_order = 2;
                rect = 141,17,653,529;
                texture = b_gui_fe_mn_main-bk;
            }
            [t:window,n:window_info_middle]
            {
                i draw_order = 80;
                rect = 280,531,524,595;
                texture = b_gui_fe_mn_info-mid;
                uvcoords = 0.000000,0.000000,3.812500,1.000000;
                wrap_mode = tiled;
            }
            [t:button,n:button_single_player]
            {
                i draw_order = 59;
                rect = 299,241,510,288;
                texture = b_gui_fe_mn_menubar-up;
                uvcoords = 0.093750,0.109375,0.917969,0.843750;
                help_text = "Enter the World (single player campaign)";
                [messages]
                {
                    none = loadtexture(b_gui_fe_mn_menubar-dis);
                    onbuttonpress = call(SelectSinglePlayer$());
                    onlbuttondown = loadtexture(b_gui_fe_mn_menubar-down);
                    onlbuttonup = loadtexture(b_gui_fe_mn_menubar-up);
                    onrolloff = loadtexture(b_gui_fe_mn_menubar-up);
                    onrollover = loadtexture(b_gui_fe_mn_menubar-over);
                }
                [t:text,n:text_single_player]
                {
                    i draw_order = 60;
                    font_type = b_gui_fnt_22p_ringbearer-gold;
                    justify = center;
                    i parent_offset = 16;
                    rect = 346,254,510,288;
                    text = "Single Player";
                    loc_font = main_menu_buttons;
                }
            }
            [t:window,n:window_continue_bg]
            {
                group = party_continue;
                rect = 529,387,785,536;
                texture = b_gui_fe_mn_main-continue;
            }
        }
        """;

    [Fact]
    public void ParsesWindowButtonAndMessages()
    {
        var doc = Ds2UiDocument.Parse(Sample);
        Assert.Equal(5, doc.Widgets.Count);
        var bg = doc.Widgets.Single(w => w.Name == "window_main_bg");
        Assert.Equal(Ds2UiWidgetKind.Window, bg.Kind);
        Assert.Equal(141, bg.Rect.X0);
        Assert.Equal(653, bg.Rect.X1);
        Assert.Equal("b_gui_fe_mn_main-bk", bg.Texture);
        Assert.Null(bg.Uv);

        var button = doc.Widgets.Single(w => w.Name == "button_single_player");
        Assert.Equal(Ds2UiWidgetKind.Button, button.Kind);
        Assert.Equal("SelectSinglePlayer$", button.Action);
        Assert.Equal("b_gui_fe_mn_menubar-over", button.HoverTexture);
        Assert.Equal("b_gui_fe_mn_menubar-down", button.DownTexture);
        Assert.Equal("b_gui_fe_mn_menubar-up", button.UpTexture);
        Assert.Equal("b_gui_fe_mn_menubar-dis", button.DisabledTexture);
        Assert.Equal("Enter the World (single player campaign)", button.HelpText);
        Assert.Equal(0.09375f, button.Uv!.Value.X0, 5);
        Assert.Equal(0.917969f, button.Uv!.Value.X1, 5);
    }

    [Fact]
    public void ChildTextInheritsParentButtonRectAndGroup()
    {
        var doc = Ds2UiDocument.Parse(Sample);
        var label = doc.Widgets.Single(w => w.Name == "text_single_player");
        Assert.Equal(Ds2UiWidgetKind.Text, label.Kind);
        Assert.Equal("Single Player", label.Text);
        Assert.Equal("center", label.Justify);
        Assert.Equal("b_gui_fnt_22p_ringbearer-gold", label.FontType);
        Assert.Equal(new Ds2UiRect(299, 241, 510, 288), label.ParentButtonRect);

        var cont = doc.Widgets.Single(w => w.Name == "window_continue_bg");
        Assert.Equal("party_continue", cont.Group);
    }

    [Fact]
    public void PreservesTiledUvAndDrawOrder()
    {
        var doc = Ds2UiDocument.Parse(Sample);
        var info = doc.Widgets.Single(w => w.Name == "window_info_middle");
        Assert.True(info.TileUv);
        Assert.Equal(3.8125f, info.Uv!.Value.X1, 5);
        Assert.Equal(new[] { "window_continue_bg", "window_main_bg",
            "button_single_player", "text_single_player", "window_info_middle" },
            doc.Widgets.Select(w => w.Name).Where(n => n is not null));
    }

    [Fact]
    public void TransformMapsAndUnmapsAuthoredRects()
    {
        // 1280x720 is 16:9: authored 800x600 fits height at 1.2 and centers.
        var t = Ds2UiTransform.Fit(1280, 720);
        Assert.Equal(1.2f, t.Scale, 4);
        Assert.Equal(160f, t.OffsetX, 3);
        Assert.Equal(0f, t.OffsetY, 3);
        var mapped = t.Map(new Ds2UiRect(299, 241, 510, 288));
        Assert.Equal(518.8f, mapped.X0, 2);
        Assert.Equal(289.2f, mapped.Y0, 2);
        Assert.Equal(772f, mapped.X1, 2);
        Assert.Equal(345.6f, mapped.Y1, 2);
        Assert.True(mapped.Contains(640, 310));
        var (ux, uy) = t.Unmap(640, 310);
        Assert.Equal(400f, ux, 2);
        Assert.Equal(258.33f, uy, 1);
    }
}
