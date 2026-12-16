using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    /// <summary>DS2 radar/compass: the data_bar.gas radar_* widget rects with
    /// b_gui_ig_m_radarblack(-lrg) background and the b_gui_ig_m_rdr(-lrg)
    /// compass ring rotating with the chase-camera yaw (north = world -Z,
    /// matching the DS1 compass convention). RadarLarge toggles through the
    /// data_bar radar_size_up/down buttons.</summary>
    public void DrawRadar(IconRenderer icons, int vw, int vh, float cameraYaw)
    {
        var t = Ds2UiTransform.Fit(vw, vh);
        string bgName = RadarLarge ? "window_radar_large_bg" : "window_radar_normal_bg";
        string frameName = RadarLarge ? "window_radar_large" : "window_radar_normal";
        var bg = _dataBarByName.GetValueOrDefault(bgName);
        if (bg is not null)
            DrawTex(icons, vw, vh, bg.Texture, bg.Rect, t,
                new Vector4(1f, 1f, 1f, 0.92f), bg.Uv ?? FullUv);
        var frame = _dataBarByName.GetValueOrDefault(frameName);
        if (frame is null || Tex(frame.Texture) is not { } ring) return;
        var r = t.Map(frame.Rect);
        float cx = (r.X0 + r.X1) * 0.5f, cy = (r.Y0 + r.Y1) * 0.5f;
        int w = Math.Max(1, (int)MathF.Round(r.Width));
        int h = Math.Max(1, (int)MathF.Round(r.Height));
        icons.DrawIconRotated(vw, vh, ring, cx, cy, w, h, -cameraYaw, White);
    }
}
