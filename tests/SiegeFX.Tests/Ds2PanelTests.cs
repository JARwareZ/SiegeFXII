using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2PanelTests
{
        [Fact]
        public void ResolvesTemplatesGridsActionsAndChildRects()
        {
            var lib = Ds2PanelLibrary.FromSources(new[] { Ds2PanelFixtures.Templates, Ds2PanelFixtures.Panel });
            var doc = lib.LoadText(Ds2PanelFixtures.Panel, "in_game_menu.gas");
            Assert.Equal(640f, doc.AuthoredWidth);
            Assert.Equal(480f, doc.AuthoredHeight);
            Assert.Equal("resume_button", doc.Centered);
            Assert.Equal(9, doc.Widgets.Count);
            Assert.NotNull(lib.Grid("ui_c_btn-up"));
            Assert.Equal(3, lib.Grid("ui_c_btn-up")!.Tiles.Count);
            Assert.Equal("b_btn-lt", lib.Grid("ui_c_btn-up")!.Tiles[0].Texture);

            var bg = doc.Find("bg")!;
            Assert.Equal(Ds2PanelKind.Window, bg.Kind);
            Assert.Equal(new Ds2UiRect(224, 147, 400, 275), bg.Rect);
            Assert.Equal(0.3f, bg.Uv!.Value.X0, 4);

            var button = doc.Find("resume_button")!;
            Assert.Equal("ui_c_btn-up", button.GridBackground);
            Assert.Equal("ui_c_btn-over", button.HoverGrid);
            Assert.Equal("ui_c_btn-down", button.DownGrid);
            Assert.Equal("resume_game", button.Action);
            var label = doc.Find("text_resume")!;
            Assert.Equal(button.Rect, label.ParentButtonRect);
            Assert.Equal("Resume Game", label.Text);
            Assert.Equal("b_gui_fnt_16p_ringbearer-gold", label.FontType);

            var check = doc.Find("check")!;
            Assert.False(check.Visible);
            Assert.False(doc.Find("child")!.Visible);
            Assert.Equal("b_box-off", check.Texture);
            Assert.Equal("b_box-on", check.CheckTexture);

            const string rotatedGas = """
                [t:interface,n:radar_overlay]
                {
                    [t:window,n:window_border_10]
                    {
                        rect = 645,266,692,380;
                        rotate_angle = 1.570796;
                        texture = b_gui_ig_m_journal_map_border;
                    }
                }
                """;
            var rotated = Ds2PanelLibrary.FromSources(new[] { rotatedGas });
            Assert.Equal(1.570796f,
                rotated.LoadText(rotatedGas, "radar_overlay.gas").Find("window_border_10")!.Rotation, 5);
            var slider = doc.Find("slider_gamma")!;
            Assert.Equal("b_slider-mid", slider.Texture);
            Assert.True(slider.TileUv);
            Assert.Equal(5.25f, slider.Uv!.Value.X1, 4);

            var tab = doc.Find("tab_audio")!;
            Assert.Equal(Ds2PanelKind.Tab, tab.Kind);
            Assert.True(tab.Active);
            Assert.Equal("ui_c_tab-down", tab.GridBackground);
            Assert.Equal("ui_c_tab-up", tab.CheckedGrid);
            Assert.Equal("show_options_audio", tab.Action);
            Assert.Equal("ui_c_dialog", doc.Find("panel_box")!.GridBackground);
        }
}
