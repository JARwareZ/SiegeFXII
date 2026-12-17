using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Per-member runtime state fed to the DS2 character_awp.gas party
/// column (up to 6 rows: character_1..character_6).</summary>
internal sealed record Ds2PartyMember(
    GlTexture? Portrait, float HpFrac, float MpFrac, float XpFrac, int ActiveSlot,
    GlTexture? Slot1, GlTexture? Slot2, GlTexture? Slot3, GlTexture? Slot4,
    bool Dead, bool Downed, bool Selected, bool HealthWarning);

/// <summary>A world-projected overhead bar request (status_bars.gas).</summary>
internal readonly record struct Ds2OverheadBar(
    int ScreenX, int ScreenY, float HpFrac, float MpFrac, bool ShowMana);

/// <summary>
/// Pure DS2 HUD geometry/state rules shared by the runtime and data-free tests:
/// character_awp row ownership, status-bar widget mapping, enemy_status border
/// selection and overlay text helpers.
/// </summary>
internal static class Ds2PartyLayout
{
    public const int MaxPartyRows = 6;

    /// <summary>Row 1..6 for a widget authored under exactly one
    /// <c>character_N</c> group; false for shared/foreign widgets.</summary>
    public static bool TryGetRow(Ds2UiWidget w, out int row)
    {
        row = 0;
        if (string.IsNullOrEmpty(w.Group)) return false;
        int found = 0;
        foreach (var raw in w.Group.Split(','))
        {
            var part = raw.Trim();
            const string prefix = "character_";
            if (!part.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            if (!int.TryParse(part[prefix.Length..], out int n) || n < 1 || n > MaxPartyRows)
                continue;
            if (found != 0 && found != n) return false;
            found = n;
        }
        if (found == 0) return false;
        row = found;
        return true;
    }

    public static bool IsRowWidget(Ds2UiWidget w, int row) =>
        TryGetRow(w, out int r) && r == row;

    /// <summary>Slot 0..3 from names like button_slot_2_1 (slot 2, row 1).</summary>
    public static bool TrySlotIndex(string name, out int slot)
    {
        slot = -1;
        const string prefix = "button_slot_";
        if (!name.StartsWith(prefix, StringComparison.Ordinal)) return false;
        var rest = name[prefix.Length..];
        int us = rest.IndexOf('_');
        if (us <= 0 || !int.TryParse(rest[..us], out int n) || n < 1 || n > 4) return false;
        slot = n - 1;
        return true;
    }

    /// <summary>Dynamic override visibility for the DS2 AWP state overlays
    /// (tombstone, warning, unconscious, selection). Other widgets keep their
    /// authored visibility.</summary>
    public static bool? StateOverlayVisible(Ds2UiWidget w, int row, Ds2PartyMember m)
    {
        if (w.Name == $"window_tombstone_{row}") return m.Dead;
        if (w.Name == $"awp_portrait_health_warning_{row}") return m.HealthWarning && !m.Dead;
        if (w.Name == $"awp_portrait_unconscious_{row}") return m.Downed && !m.Dead;
        if (w.Name == $"awp_portrait_selection_{row}") return m.Selected;
        return null;
    }

    public static bool IsHiddenAwpChrome(Ds2UiWidget w) =>
        w.Name.StartsWith("window_enchantment", StringComparison.OrdinalIgnoreCase)
        || w.Name.StartsWith("awp_skill_up_", StringComparison.Ordinal)
        || w.Name.StartsWith("awp_portrait_health_warning_", StringComparison.Ordinal)
        || w.Name.StartsWith("awp_portrait_unconscious_", StringComparison.Ordinal)
        || w.Name.StartsWith("window_tombstone_", StringComparison.Ordinal)
        || w.Name.StartsWith("awp_portrait_selection_", StringComparison.Ordinal);

    /// <summary>status_bars.gas stores one bar per party slot; we select the
    /// shared geometry pair and clip the widget's own GAS texture/UV by frac.</summary>
    public static string HealthBarName(int slot) =>
        slot is >= 1 and <= 8 ? $"health_bar_{slot}" : "health_bar_enemy";

    public static string ManaBarName(int slot) =>
        slot is >= 1 and <= 8 ? $"mana_bar_{slot}" : "mana_bar_enemy";

    /// <summary>enemy_status.gas authors 5 progressively larger monster-bar
    /// frames (01..05) for bigger enemies; map max life onto that authored
    /// progression instead of inventing chrome.</summary>
    public static string EnemyBorderName(float maxLife) => maxLife switch
    {
        >= 800f => "enemy_border_5",
        >= 400f => "enemy_border_4",
        >= 150f => "enemy_border_3",
        >= 60f => "enemy_border_2",
        _ => "enemy_border_1",
    };

    /// <summary>Chapters are keyed chapter_N; the DS2 chapter_message.gas text
    /// boxes get the human label while the authored graphic halves frame it.</summary>
    public static string ChapterLabel(string chapterKey)
    {
        int us = chapterKey.LastIndexOf('_');
        if (us >= 0 && int.TryParse(chapterKey[(us + 1)..], out int n))
            return $"Chapter {n}";
        return chapterKey.Replace('_', ' ');
    }

    /// <summary>Reference-scale transform for 640x480 authored DS2 files
    /// (status_bars, rollover_help, load_bar) anchored top-left for HUD use.</summary>
    public static float HudScale640(int vw, int vh) =>
        MathF.Min(vw / 640f, vh / 480f);

    /// <summary>Center-anchored content rect for the DS2 rollover_help plate,
    /// clamped inside the viewport with a small margin.</summary>
    public static Ds2UiRect CardRect(int vw, int vh, int contentW, int contentH,
        float pad, int nearX, int nearY)
    {
        int w = Math.Min(vw - 8, Math.Max(1, contentW + (int)MathF.Round(pad * 2)));
        int h = Math.Min(vh - 8, Math.Max(1, contentH + (int)MathF.Round(pad * 2)));
        int x = nearX >= 0 ? nearX : (vw - w) / 2;
        int y = nearY >= 0 ? nearY : (vh - h) / 2;
        x = Math.Clamp(x, 4, Math.Max(4, vw - w - 4));
        y = Math.Clamp(y, 4, Math.Max(4, vh - h - 4));
        return new Ds2UiRect(x, y, x + w, y + h);
    }
}
