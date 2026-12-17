using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    Ds2UiDocument? _statusBars, _enemyStatus;
    readonly Dictionary<string, Ds2UiWidget> _statusBarsByName = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Ds2UiWidget> _enemyStatusByName = new(StringComparer.OrdinalIgnoreCase);

    void EnsurePartyDocs()
    {
        if (_statusBars is not null) return;
        _statusBars = LoadDoc("status_bars.gas");
        _enemyStatus = LoadDoc("enemy_status.gas");
        foreach (var w in _statusBars.Widgets) _statusBarsByName[w.Name] = w;
        foreach (var w in _enemyStatus!.Widgets) _enemyStatusByName[w.Name] = w;
    }

    /// <summary>Draws DS2 overhead HP/MP bars (status_bars.gas: the authored
    /// b_gui_ig_m_awp2_panel strips) at the supplied world-projected head
    /// positions. No custom plates: only the gas texture clipped by fraction.</summary>
    public void DrawOverheadStatusBars(IconRenderer icons, int vw, int vh,
        IReadOnlyList<Ds2OverheadBar> bars)
    {
        if (bars.Count == 0) return;
        EnsurePartyDocs();
        var hpW = _statusBarsByName.GetValueOrDefault("health_bar_1");
        var mpW = _statusBarsByName.GetValueOrDefault("mana_bar_1");
        if (hpW is null || mpW is null) return;
        float scale = Ds2PartyLayout.HudScale640(vw, vh);
        int barW = Math.Max(1, (int)MathF.Round(hpW.Rect.Width * scale));
        int hpH = Math.Max(1, (int)MathF.Round(hpW.Rect.Height * scale));
        int mpH = Math.Max(1, (int)MathF.Round(mpW.Rect.Height * scale));
        foreach (var bar in bars)
        {
            int x = bar.ScreenX - barW / 2;
            int y = bar.ScreenY;
            DrawClippedAt(icons, vw, vh, hpW, x, y, barW, hpH, bar.HpFrac,
                new Vector4(1f, 1f, 1f, hpW.Alpha));
            if (bar.ShowMana)
                DrawClippedAt(icons, vw, vh, mpW, x, y + hpH + 1, barW, mpH, bar.MpFrac,
                    new Vector4(1f, 1f, 1f, mpW.Alpha));
        }
    }

    /// <summary>Renders enemy_status.gas: the authored monster_bar frame,
    /// dim health box, clipped health fill and centered 12p name.</summary>
    public void DrawEnemyStatus(IconRenderer icons, TextRenderer? text, int vw, int vh,
        string name, float hpFrac, float maxLife)
    {
        EnsurePartyDocs();
        var layout = Ds2UiLayout.ForHud(vw, vh);
        string borderName = Ds2PartyLayout.EnemyBorderName(maxLife);
        if (_enemyStatusByName.GetValueOrDefault(borderName) is { } border)
            DrawTex(icons, vw, vh, border.Texture, border, layout,
                new Vector4(1f, 1f, 1f, border.Alpha));
        if (_enemyStatusByName.GetValueOrDefault("window_enemy_health_bg") is { } bg)
            DrawTex(icons, vw, vh, bg.Texture, bg, layout,
                new Vector4(1f, 1f, 1f, bg.Alpha));
        if (_enemyStatusByName.GetValueOrDefault("status_bar_enemy") is { } hp)
            DrawClippedTex(icons, vw, vh, hp.Texture, hp, layout,
                Math.Clamp(hpFrac, 0f, 1f), new Vector4(1f, 1f, 1f, hp.Alpha));
        if (text is null || _enemyStatusByName.GetValueOrDefault("text_enemy_data") is not { } data)
            return;
        var r = layout.Map(data);
        string font = data.FontType ?? "b_gui_fnt_12p_ringbearer-gold";
        int ts = Math.Max(1, (int)MathF.Round(layout.Scale));
        int tw = text.MeasureWidth(font, name) * ts;
        int th = text.LineHeightOf(font) * ts;
        int tx = (int)MathF.Round(r.X0 + (r.Width - tw) * 0.5f);
        int ty = (int)MathF.Round(r.Y0 + (r.Height - th) * 0.5f);
        if (text.HasFontVariant(font))
            text.DrawString(font, vw, vh, name, tx, ty, Vector4.One, ts);
        else
            text.DrawString(vw, vh, name, tx, ty, Vector4.One, ts);
    }

    void DrawClippedAt(IconRenderer icons, int vw, int vh, Ds2UiWidget w,
        int x, int y, int width, int height, float frac, Vector4 tint)
    {
        var tex = Tex(w.Texture);
        if (tex is null) return;
        frac = Math.Clamp(frac, 0f, 1f);
        if (frac <= 0f) return;
        int fillW = Math.Max(1, (int)MathF.Round(width * frac));
        var gasUv = w.Uv ?? Ds2UiUv.Full;
        float u1 = gasUv.X0 + (gasUv.X1 - gasUv.X0) * frac;
        var uv = Ds2UiUv.ToVisualTopDown(new Ds2UiRect(gasUv.X0, gasUv.Y0, u1, gasUv.Y1));
        icons.DrawIcon(vw, vh, tex, x, y, fillW, height, tint,
            uv.X0, uv.Y0, uv.X1, uv.Y1);
    }
}
