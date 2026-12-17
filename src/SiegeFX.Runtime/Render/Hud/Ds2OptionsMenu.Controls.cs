using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2OptionsMenu
{
    static readonly string[] FallbackResolutions =
        { "1280x720", "1600x900", "1920x1080", "2560x1440", "3440x1440", "3840x2160" };
    static readonly string[] ShadowValues = { "none", "simple_party", "complex_party" };
    static readonly string[] FilterValues = { "bilinear", "trilinear", "anisotropic" };

    static bool IsTabInteractive(Ds2PanelWidget w) =>
        w.Kind is Ds2PanelKind.Slider or Ds2PanelKind.ComboBox
        || w.Name is "button_defaults" or "button_texture_filtering" or "button_sound"
            or "button_eax" or "button_bindings" or "button_flip_mouse"
            or "button_inverse_camera_x" or "button_inverse_y_camera"
            or "button_lock_camera_x" or "button_lock_camera_y"
            or "button_screen_edge_tracking" or "button_framerate"
            or "button_priority_boost" or "button_tutorial_tips" or "button_showtooltips"
            or "button_item_filters" or "button_reset_dialogs"
            or "button_attack_automation" or "button_defend_automation" or "button_item_filter";

    static bool IsSubScreenInteractive(Ds2PanelWidget w) =>
        w.Name is "button_back" or "button_defaults" or "button_filter_ok"
            or "button_filter_cancel" or "button_x"
        || w.Name.StartsWith("checkbox_filter_", StringComparison.OrdinalIgnoreCase);

    static void CycleInt<T>(ref T value, T[] options, bool backward) where T : IEquatable<T>
    {
        int i = Array.IndexOf(options, value);
        value = i < 0 ? options[0]
            : options[(i + (backward ? options.Length - 1 : 1)) % options.Length];
    }

    void UpdateSliderDrag(Ds2PanelRenderer r, int vw, int vh, float px, OptionsMenuPanel panel)
    {
        if (_dragSlider is null) return;
        var doc = TabDoc(panel);
        var w = doc.Find(_dragSlider);
        if (w is null) return;
        var rr = Ds2PanelRenderer.Transform(doc, vw, vh).Map(w.Rect);
        float t = Math.Clamp((px - rr.X0) / MathF.Max(1f, rr.Width), 0f, 1f);
        var s = panel.Staged;
        switch (_dragSlider)
        {
            case "slider_gamma": s.Gamma = t * 2f; break;
            case "slider_objectdetail": s.ObjectDetail = t; break;
            case "slider_mastervolume": s.MasterVolume = (int)MathF.Round(t * 127f); AudioChanged = true; break;
            case "slider_musicvolume": s.MusicVolume = (int)MathF.Round(t * 127f); AudioChanged = true; break;
            case "slider_sfxvolume": s.SfxVolume = (int)MathF.Round(t * 127f); AudioChanged = true; break;
            case "slider_ambientvolume": s.AmbientVolume = (int)MathF.Round(t * 127f); AudioChanged = true; break;
            case "slider_voicevolume": s.VoiceVolume = (int)MathF.Round(t * 127f); AudioChanged = true; break;
            case "slider_camera_sensitivity": s.CameraSensitivity = (int)MathF.Round(t * 100f); break;
            case "slider_mouse_sensitivity": s.MouseSensitivity = (int)MathF.Round(t * 100f); break;
        }
    }

    void ClickDs1Rect(OptionsMenuPanel panel, (int X, int Y, int W, int H) rect,
        int vw, int vh, bool pressRelease)
    {
        float s = Hud.HudScale.Modal(vw, vh);
        int dx = (vw - (int)MathF.Round(640f * s)) / 2;
        int dy = (vh - (int)MathF.Round(480f * s)) / 2;
        int x = dx + (int)MathF.Round((rect.X + rect.W * 0.5f) * s);
        int y = dy + (int)MathF.Round((rect.Y + rect.H * 0.5f) * s);
        if (pressRelease) panel.OnMouseDown(x, y, vw, vh);
        panel.OnMouseUp(x, y, vw, vh);
    }

    void ApplyClick(Ds2PanelRenderer r, int vw, int vh, Ds2PanelWidget hit,
        OptionsMenuPanel panel, bool backward)
    {
        var s = panel.Staged;
        if (_sub == SubScreen.Bindings)
        {
            if (hit.Name == "button_defaults")
                ClickDs1Rect(panel, (361, 318, 140, 16), vw, vh, pressRelease: true);
            else if (hit.Name == "button_back")
            {
                _sub = SubScreen.None;
                panel.CloseSubScreenHotkeys();
            }
            return;
        }
        if (_sub == SubScreen.ItemFilters)
        {
            if (hit.Name is "button_filter_ok" or "button_filter_cancel" or "button_x")
                _sub = SubScreen.None;
            else if (hit.Name.StartsWith("checkbox_filter_", StringComparison.OrdinalIgnoreCase))
            {
                if (!_filtersOn.Remove(hit.Name)) _filtersOn.Add(hit.Name);
            }
            return;
        }
        switch (hit.Name)
        {
            case "tab_video": ClickDs1Rect(panel, (118, 67, 81, 16), vw, vh, true); return;
            case "tab_audio": ClickDs1Rect(panel, (199, 67, 81, 16), vw, vh, true); return;
            case "tab_input": ClickDs1Rect(panel, (280, 67, 81, 16), vw, vh, true); return;
            case "tab_game": ClickDs1Rect(panel, (361, 67, 81, 16), vw, vh, true); return;
            case "button_ok": ClickDs1Rect(panel, (200, 358, 110, 16), vw, vh, true); return;
            case "button_cancel": ClickDs1Rect(panel, (330, 358, 110, 16), vw, vh, true); return;
            case "button_defaults": ClickDs1Rect(panel, (361, 318, 140, 16), vw, vh, true); return;
            case "button_bindings":
                _sub = SubScreen.Bindings; _bindScroll = 0; panel.OpenSubScreenHotkeys(); return;
            case "button_item_filters": _sub = SubScreen.ItemFilters; return;
            case "button_texture_filtering": CycleInt(ref s.TextureFiltering, FilterValues, backward); return;
            case "combo_shadows": CycleInt(ref s.Shadows, ShadowValues, backward); return;
            case "combo_screen_res":
                var opts = panel.ResolutionOptions is { Length: > 0 } ro ? ro : FallbackResolutions;
                CycleInt(ref s.Resolution, opts, backward); return;
            case "button_sound": s.SoundEnabled = !s.SoundEnabled; AudioChanged = true; return;
            case "button_eax": s.EaxEnabled = !s.EaxEnabled; AudioChanged = true; return;
            case "button_flip_mouse": _flipMouse = !_flipMouse; return;
            case "button_inverse_camera_x": s.CameraInverseX = !s.CameraInverseX; return;
            case "button_inverse_y_camera": s.CameraInverseY = !s.CameraInverseY; return;
            case "button_screen_edge_tracking": s.ScreenEdgeTracking = !s.ScreenEdgeTracking; return;
            case "button_lock_camera_x": s.LockCameraX = !s.LockCameraX; return;
            case "button_lock_camera_y": s.LockCameraY = !s.LockCameraY; return;
            case "button_framerate": s.ShowFramerate = !s.ShowFramerate; return;
            case "button_priority_boost": s.PriorityBoost = !s.PriorityBoost; return;
            case "button_tutorial_tips": s.TutorialTips = !s.TutorialTips; return;
            case "button_showtooltips": s.ShowTooltips = !s.ShowTooltips; return;
        }
    }
}
