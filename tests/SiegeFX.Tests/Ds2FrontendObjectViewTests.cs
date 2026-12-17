using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2FrontendObjectViewTests
{
    [Fact]
    public void ParsesObjectViewWidgetCameraSettings()
    {
        const string gas = """
            [t:interface,n:main_menu]
            {
                [t:button,n:button_about_bg] { rect = 297,389,508,438; }
                [t:object_view,n:object_view_continue]
                {
                    b cam_auto_center = true;
                    b cam_auto_reset = false;
                    b cam_right_button_rotate = false;
                    b cam_user_rotate = true;
                    b consumable = true;
                    f cam_pos_init_z = 2.600000;
                    f cam_pos_max_z = 2.600000;
                    f cam_pos_z = 2.600000;
                    f cam_pos_zoom_in_z = 1.000000;
                    f cam_pos_zoom_out_z = 2.600000;
                    i draw_order = 25;
                    group = party_continue;
                    rect = 525,199,791,399;
                    b obj_feet_plant_with_scale = true;
                    b obj_update_center = false;
                    f obj_rot_step_y = 0.100000;
                }
            }
            """;
        var views = Ds2FrontendObjectView.Parse(gas);
        var view = Assert.Single(views);
        Assert.Equal("object_view_continue", view.Name);
        Assert.Equal("party_continue", view.Group);
        Assert.Equal(new Ds2UiRect(525, 199, 791, 399), view.Rect);
        Assert.True(view.CamAutoCenter);
        Assert.False(view.CamAutoReset);
        Assert.True(view.CamUserRotate);
        Assert.True(view.Consumable);
        Assert.Equal(2.6f, view.CamPosInitZ, 3);
        Assert.Equal(1.0f, view.CamPosZoomInZ, 3);
        Assert.Equal(0.1f, view.ObjRotStepY, 3);
        Assert.True(view.ObjFeetPlantWithScale);
        Assert.False(view.ObjUpdateCenter);
        Assert.Same(view, Ds2FrontendObjectView.Find(views, "OBJECT_VIEW_CONTINUE"));
    }
}
