using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2FrontendLightsTests
{
    [Fact]
    public void ParsesFrontendLightsAmbienceLightsAndRamps()
    {
        const string gas = """
            [frontend_lights]
            {
                [ui_beach_scene]
                {
                    ambience = 0xff3b191b;
                    [light*]
                    {
                        lightsource_type = infinite;
                        color = 0xff530000;
                        direction = -7.32,7.393,0;
                        intensity = 1.5;
                    }
                    [light*]
                    {
                        lightsource_type = point;
                        color = 0xff530000;
                        intensity = .5;
                        position = -4.0, 7.0, 2.0;
                        inner_radius = 2;
                        outer_radius = 5;
                        [notifications]
                        {
                            [to_main_menu]
                            {
                                ramp = true;
                                ramp_duration = 2.5;
                                start_intensity = 0.0;
                                intensity = 1.0;
                            }
                        }
                    }
                    [notifications]
                    {
                        [to_main_menu]
                        {
                            ramp = true;
                            ramp_duration = 6.0;
                            start_ambience = 0xff000000;
                            ambience = 0xff404040;
                        }
                    }
                }
                /*[ui_commented_out] { ambience = 0xff000000; }*/
            }
            """;

        var lights = Ds2FrontendLights.Parse(gas);
        var beach = lights.Get("ui_beach_scene");
        Assert.NotNull(beach);
        Assert.Equal(0xff3b191bu, beach!.AmbienceArgb);
        var amb = beach.Ambience;
        Assert.Equal(0x3b / 255f, amb.X, 4);
        Assert.Equal(0x19 / 255f, amb.Y, 4);
        Assert.Equal(0x1b / 255f, amb.Z, 4);

        Assert.Equal(2, beach.Lights.Count);
        var inf = beach.Lights[0];
        Assert.Equal(Ds2LightSourceType.Infinite, inf.Type);
        Assert.Equal(1.5f, inf.Intensity, 4);
        Assert.Equal(-7.32f, inf.Direction.X, 3);
        Assert.Equal(7.393f, inf.Direction.Y, 3);
        Assert.Equal(0f, inf.Direction.Z, 3);
        Assert.Equal(0x53 / 255f, inf.Color.X, 4);
        Assert.Equal(0f, inf.Color.Y, 4);

        var point = beach.Lights[1];
        Assert.Equal(Ds2LightSourceType.Point, point.Type);
        Assert.Equal(0.5f, point.Intensity, 4);
        Assert.Equal(new Vector3(-4f, 7f, 2f), point.Position);
        Assert.Equal(2f, point.InnerRadius, 3);
        Assert.Equal(5f, point.OuterRadius, 3);
        var lightRamp = Assert.Single(point.Notifications);
        Assert.Equal("to_main_menu", lightRamp.Name);
        Assert.True(lightRamp.Ramp);
        Assert.Equal(2.5f, lightRamp.RampDuration, 3);
        Assert.Equal(0f, lightRamp.StartIntensity, 3);
        Assert.Equal(1f, lightRamp.EndIntensity, 3);

        var ambRamp = Assert.Single(beach.Notifications);
        Assert.Equal("to_main_menu", ambRamp.Name);
        Assert.Equal(6f, ambRamp.RampDuration, 3);
        Assert.Equal(0xff000000u, ambRamp.StartAmbienceArgb);
        Assert.Equal(0xff404040u, ambRamp.AmbienceArgb);

        Assert.Null(lights.Get("ui_commented_out"));
    }


    [Fact]
    public void ParsesSpotLightConesAndMissingNotificationFields()
    {
        const string gas = """
            [frontend_lights]
            {
                [ui_spot]
                {
                    ambience = 0xffffffff;
                    [light*]
                    {
                        lightsource_type = spot;
                        color = 0x80ff8000;
                        direction = 0,0.7071,0.7071;
                        position = 1,2,3;
                        intensity = 2;
                        inner_cone = 0.2;
                        outer_cone = 0.8;
                    }
                }
            }
            """;
        var light = Assert.Single(Ds2FrontendLights.Parse(gas).Get("ui_spot")!.Lights);
        Assert.Equal(Ds2LightSourceType.Spot, light.Type);
        Assert.Equal(0.2f, light.InnerCone, 3);
        Assert.Equal(0.8f, light.OuterCone, 3);
        Assert.Equal(1f, light.Color.X, 3);
        Assert.Equal(0x80 / 255f, light.Color.Y, 5);
        Assert.Equal(0f, light.Color.Z, 3);
    }

}
