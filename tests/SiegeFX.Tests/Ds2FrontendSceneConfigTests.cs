using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2FrontendSceneConfigTests
{
    [Fact]
    public void ParsesFrontendSceneTemplatesAndAnimations()
    {
        const string gas = """
            [t:template,n:ui]
            {
                [aspect] { }
            }
            [t:template,n:ui_beach_scene]
            {
                specializes = ui;
                [aspect]
                {
                    model = m_gui_fe_m_mn_menu-beachscene;
                }
            }
            [t:template,n:ui_banner_1]
            {
                specializes = ui;
                [aspect]
                {
                    model = m_gui_fe_m_mn_menu-banner-01;
                }
                [body]
                {
                    initial_chore = chore_misc;
                    [chore_dictionary]
                    {
                        [chore_misc]
                        {
                            skrit = ui_transition;
                            [anim_files]
                            {
                                00 = a_gui_fe_m_mn_menu-banner-01-sway;
                            }
                        }
                    }
                }
            }
            [t:template,n:ui_fire_placard]
            {
                specializes = ui;
                [aspect]
                {
                    model = m_gui_fe_m_mn_menu-fireplacard;
                    [textures]
                    {
                        0 = b_gui_fe_mn_fire_01;
                    }
                }
            }
            """;
        var cfg = Ds2FrontendSceneConfig.Parse(gas);
        Assert.Equal(3, cfg.Templates.Count);
        Assert.Equal("m_gui_fe_m_mn_menu-beachscene",
            cfg.Get(Ds2FrontendSceneConfig.BeachScene)!.Model);
        var banner = cfg.Get(Ds2FrontendSceneConfig.Banner1)!;
        Assert.Equal("chore_misc", banner.InitialChore);
        Assert.Equal(["a_gui_fe_m_mn_menu-banner-01-sway"], banner.AnimFiles);
        Assert.Equal("b_gui_fe_mn_fire_01",
            cfg.Get(Ds2FrontendSceneConfig.FirePlacard)!.TextureOverride0);
        Assert.Null(cfg.Get("ui"));
    }


    [Fact]
    public void ParsesFireTsdFrameSequence()
    {
        const string gas = """
            [t:tsd,n:b_gui_fe_mn_fire_01]
            {
                b hasalpha = true;
                i layer1numframes = 3;
                f layer1secondsperframe = 0.05;
                layer1texture1 = b_gui_fe_mn_fire_01;
                layer1texture2 = b_gui_fe_mn_fire_02;
                layer1texture3 = b_gui_fe_mn_fire_03;
                b timesyncanimation = true;
            }
            """;
        var frames = Ds2FrontendTextureFrames.Parse(gas, "b_gui_fe_mn_fire_01");
        Assert.NotNull(frames);
        Assert.Equal(3, frames!.Textures.Count);
        Assert.Equal(0.05f, frames.SecondsPerFrame, 3);
        Assert.Equal("b_gui_fe_mn_fire_01", frames.TextureAt(0.0));
        Assert.Equal("b_gui_fe_mn_fire_02", frames.TextureAt(0.06));
        Assert.Equal("b_gui_fe_mn_fire_03", frames.TextureAt(0.11));
        Assert.Equal("b_gui_fe_mn_fire_01", frames.TextureAt(0.16));
        Assert.Null(Ds2FrontendTextureFrames.Parse(gas, "missing"));
    }

}
