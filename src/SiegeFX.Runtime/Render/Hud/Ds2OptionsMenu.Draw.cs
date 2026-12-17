using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2OptionsMenu
{
    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, OptionsMenuPanel panel)
    {
        if (icons is null) return;
        r.DrawTexture(icons, vw, vh, "b_gui_el_64pxtile-black-mid",
            new Ds2UiRect(0, 0, vw, vh), new Vector4(1f, 1f, 1f, 0.55f));
        var mainState = new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Checked = w => w.Name switch
            {
                "tab_video" => panel.ActiveTab == OptionsMenuPanel.Tab.Video,
                "tab_audio" => panel.ActiveTab == OptionsMenuPanel.Tab.Audio,
                "tab_input" => panel.ActiveTab == OptionsMenuPanel.Tab.Input,
                "tab_game" => panel.ActiveTab == OptionsMenuPanel.Tab.Game,
                _ => false,
            },
        };
        r.DrawDocument(icons, text, null, _main, vw, vh, mainState);
        if (_sub == SubScreen.Bindings)
            r.DrawDocument(icons, text, null, _bindings, vw, vh, BindingsState(panel));
        else if (_sub == SubScreen.ItemFilters)
            r.DrawDocument(icons, text, null, _filters, vw, vh, FiltersState());
        else
        {
            var doc = TabDoc(panel);
            r.DrawDocument(icons, text, null, doc, vw, vh, TabState(panel, doc));
        }
    }

    Ds2PanelState TabState(OptionsMenuPanel panel, Ds2PanelDocument doc)
    {
        var s = panel.Staged;
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (ReferenceEquals(doc, _video))
        {
            overrides["button_texture_filtering_text"] = TitleCase(s.TextureFiltering);
            overrides["combo_screen_res"] = s.Resolution;
            overrides["combo_shadows"] = s.Shadows switch
            {
                "none" => "Off", "simple_party" => "Simple", "complex_party" => "Complex", _ => s.Shadows,
            };
            overrides["combo_box_shaders"] = "Complex";
        }
        else if (ReferenceEquals(doc, _audio))
        {
            overrides["button_sound_text"] = s.SoundEnabled ? "On" : "Off";
            overrides["button_eax_text"] = s.EaxEnabled ? "On" : "Off";
        }
        else if (ReferenceEquals(doc, _input))
        {
            overrides["button_flip_mouse_text"] = _flipMouse ? "On" : "Off";
            overrides["button_inverse_camera_x_text"] = s.CameraInverseX ? "On" : "Off";
            overrides["button_inverse_camera_y_text"] = s.CameraInverseY ? "On" : "Off";
            overrides["button_screen_edge_tracking_text"] = s.ScreenEdgeTracking ? "On" : "Off";
            overrides["button_lock_camera_x_text"] = s.LockCameraX ? "On" : "Off";
            overrides["button_lock_camera_y_text"] = s.LockCameraY ? "On" : "Off";
        }
        else if (ReferenceEquals(doc, _game))
        {
            overrides["button_framerate_text"] = s.ShowFramerate ? "On" : "Off";
            overrides["button_priority_boost_text"] = s.PriorityBoost ? "On" : "Off";
            overrides["button_tutorial_text"] = s.TutorialTips ? "On" : "Off";
            overrides["button_showtooltips_text"] = s.ShowTooltips ? "On" : "Off";
            overrides["button_attack_automation_text"] = "N/A";
            overrides["button_defend_automation_text"] = "N/A";
        }
        return new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Visible = w => w.Name is "button_attack_automation_text"
                or "button_defend_automation_text" || w.Visible,
            Text = w => overrides.TryGetValue(w.Name, out var v) ? v : null,
            SliderFraction = w => SliderFraction(w.Name, s),
        };
    }

    Ds2PanelState BindingsState(OptionsMenuPanel panel)
    {
        var staged = panel.StagedBindingsSnapshot();
        var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var defs = KeyBindingRegistry.Defs;
        int max = Math.Max(0, defs.Length - 10);
        _bindScroll = Math.Clamp(_bindScroll, 0, max);
        for (int i = 0; i < 10; i++)
        {
            int idx = _bindScroll + i;
            if (idx >= defs.Length) break;
            var def = defs[idx];
            overrides[$"binding{i}_text"] = def.Name;
            string p = def.DefPrimary, sec = def.DefSecondary;
            if (staged.TryGetValue(def.Id, out var slots) && slots.Length > 0)
            {
                p = slots[0];
                sec = slots.Length > 1 ? slots[1] : "";
            }
            overrides[$"binding{i}_key0"] = PrettyToken(p);
            overrides[$"binding{i}_key1"] = PrettyToken(sec);
        }
        return new Ds2PanelState
        {
            HoverName = HoverName,
            PressedName = PressedName,
            Text = w => overrides.TryGetValue(w.Name, out var v) ? v : null,
            SliderFraction = w => w.Name == "scroll_bindings"
                ? (max == 0 ? 0f : _bindScroll / (float)max) : null,
            Checked = null,
        };
    }

    Ds2PanelState FiltersState() => new()
    {
        HoverName = HoverName,
        PressedName = PressedName,
        Checked = w => _filtersOn.Contains(w.Name),
    };

    static float? SliderFraction(string name, OptionsMenuPanel.Settings s) => name switch
    {
        "slider_gamma" => s.Gamma / 2f,
        "slider_objectdetail" => s.ObjectDetail,
        "slider_mastervolume" => s.MasterVolume / 127f,
        "slider_musicvolume" => s.MusicVolume / 127f,
        "slider_sfxvolume" => s.SfxVolume / 127f,
        "slider_ambientvolume" => s.AmbientVolume / 127f,
        "slider_voicevolume" => s.VoiceVolume / 127f,
        "slider_camera_sensitivity" => s.CameraSensitivity / 100f,
        "slider_mouse_sensitivity" => s.MouseSensitivity / 100f,
        _ => null,
    };

    static string TitleCase(string s) => s.Length == 0 ? s
        : char.ToUpperInvariant(s[0]) + s[1..].ToLowerInvariant();

    static string PrettyToken(string token)
    {
        if (string.IsNullOrEmpty(token)) return "";
        return token.Replace("ctrl+", "Ctrl+").Replace("alt+", "Alt+")
            .Replace("shift+", "Shift+");
    }
}
