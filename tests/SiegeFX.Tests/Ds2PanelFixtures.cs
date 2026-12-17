using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static class Ds2PanelFixtures
{
    internal const string Templates = """
            [t:button,n:button_small]
            {
                gi_background = ui_c_btn-up;
                [messages]
                {
                    onrollover = loadgridimage(ui_c_btn-over);
                    onlbuttondown = loadgridimage(ui_c_btn-down);
                }
            }
            [t:dialog_box,n:dialog_main]
            { gi_background = ui_c_dialog; }
            [t:checkbox,n:checkbox_standard]
            {
                texture = b_box-off;
                check_texture = b_box-on;
            }
            [t:slider,n:slider_track]
            { texture = b_slider-mid; }
            [t:tab,n:tab-small]
            {
                gi_background = ui_c_tab-down;
                [messages]
                {
                    onrollover = loadgridimage(ui_c_tab-over);
                    oncheck = loadgridimage(ui_c_tab-up);
                }
            }
            [t:grid_image,n:ui_c_btn-up]
            {
                grid_type = three_by_one;
                [t:tile,n:1] { texture = b_btn-lt; }
                [t:tile,n:2] { texture = b_btn-mid; }
                [t:tile,n:3] { texture = b_btn-rt; }
            }
            [t:grid_image,n:ui_c_btn-over] { grid_type = three_by_one; [t:tile,n:1] { texture = b_btn-lt; } }
            [t:grid_image,n:ui_c_btn-down] { grid_type = three_by_one; [t:tile,n:1] { texture = b_btn-lt; } }
            [t:grid_image,n:ui_c_dialog]
            {
                grid_type = three_by_three;
                [t:tile,n:1] { texture = b_dlg-tl; }
            }
            [t:grid_image,n:ui_c_tab-down] { grid_type = three_by_one; [t:tile,n:1] { texture = b_tab-down; } }
            [t:grid_image,n:ui_c_tab-over] { grid_type = three_by_one; [t:tile,n:1] { texture = b_tab-over; } }
            [t:grid_image,n:ui_c_tab-up] { grid_type = three_by_one; [t:tile,n:1] { texture = b_tab-up; } }
            """;

    internal const string Panel = """
            [in_game_menu]
            {
                centered = resume_button;
                intended_resolution_width = 640;
                intended_resolution_height = 480;
                [t:window,n:bg]
                {
                    i draw_order = 2;
                    rect = 224,147,400,275;
                    texture = b_bg;
                    uvcoords = 0.300000,0.000000,1.000000,1.000000;
                }
                [t:button,n:resume_button]
                {
                    common_template = button_small;
                    i draw_order = 21;
                    rect = 320,240,480,272;
                    [messages]
                    {
                        onbuttonpress = notify(resume_game) & playsound(s_ui);
                    }
                    [t:text,n:text_resume]
                    {
                        i draw_order = 22;
                        font_type = b_gui_fnt_16p_ringbearer-gold;
                        justify = center;
                        rect = 358,248,480,272;
                        text = "Resume Game";
                    }
                }
                [t:checkbox,n:check]
                {
                    visible = false;
                    common_template = checkbox_standard;
                    rect = 195,463,211,479;
                    [t:text,n:child]
                    {
                        rect = 214,463,377,477;
                        text = "hidden child";
                    }
                }
                [t:slider,n:slider_gamma]
                {
                    common_template = slider_track;
                    rect = 453,274,537,290;
                    uvcoords = 0.000000,0.000000,5.250000,1.000000;
                    wrap_mode = tiled;
                }
                [t:tab,n:tab_audio]
                {
                    common_template = tab-small;
                    active = true;
                    rect = 299,132,401,158;
                    [messages]
                    {
                        oncheck = notify(show_options_audio);
                    }
                    [t:text,n:tab_audio_text]
                    {
                        font_type = b_gui_fnt_12p_ringbearer-gold;
                        justify = center;
                        rect = 335,139,401,158;
                        text = "Audio";
                    }
                }
                [t:dialog_box,n:panel_box]
                {
                    common_template = dialog_main;
                    rect = 150,89,650,511;
                }
            }
            """;

    internal static Ds2PanelDocument ParsePanel()
    {
            var lib = Ds2PanelLibrary.FromSources(new[] { Templates, Panel });
            return lib.LoadText(Panel, "in_game_menu.gas");
    }
}
