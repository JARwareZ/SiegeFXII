using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    /// <summary>DS2 character_awp.gas panel for the active player (group
    /// character_1): portrait frame, HP/MP/level bars, quick-slot columns and
    /// skill button, using the awp2 DDS atlas slices from the GAS.</summary>
    public void DrawCharacterAwp(IconRenderer icons, int vw, int vh,
        GlTexture? portrait, float hpFrac, float mpFrac, float xpFrac, int activeSlot,
        GlTexture? slot1, GlTexture? slot2, GlTexture? slot3, GlTexture? slot4)
    {
        var t = Ds2UiTransform.Fit(vw, vh);
        var slotIcons = new[] { slot1, slot2, slot3, slot4 };
        foreach (var w in _awp.Widgets)
        {
            if (!IsPlayerAwpWidget(w) || IsPowerWidget(w)) continue;
            if (w.Kind == Ds2UiWidgetKind.SelectionTexture) continue;
            if (!AwpWidgetVisible(w)) continue;
            if (w.Name.StartsWith("awp_itemslot_portrait_1", StringComparison.Ordinal))
            {
                DrawAwpPortrait(icons, vw, vh, t, w, portrait);
                continue;
            }
            if (w.Kind == Ds2UiWidgetKind.RadioButton
                && w.Name.StartsWith("button_slot_", StringComparison.Ordinal)
                && TrySlotIndex(w.Name, out int slot) && slot >= 0 && slot < 4)
            {
                if (slotIcons[slot] is { } ico)
                {
                    var r = t.Map(w.Rect);
                    int inset = Math.Max(1, (int)MathF.Round(2f * t.Scale));
                    icons.DrawIcon(vw, vh, ico,
                        (int)MathF.Round(r.X0) + inset, (int)MathF.Round(r.Y0) + inset,
                        Math.Max(1, (int)MathF.Round(r.Width) - 2 * inset),
                        Math.Max(1, (int)MathF.Round(r.Height) - 2 * inset), White);
                }
                continue;
            }
            if (w.Kind == Ds2UiWidgetKind.StatusBar)
            {
                if (w.Name.Contains("_restore_", StringComparison.Ordinal)) continue;
                float? frac = w.Name == "awp_status_health_1" ? hpFrac
                    : w.Name == "awp_status_mana_1" ? mpFrac
                    : w.Name == "status_bar_level_1" ? xpFrac : null;
                if (frac is { } f)
                    DrawClippedTex(icons, vw, vh, w.Texture, w.Rect, t, w.Uv ?? FullUv,
                        f, new Vector4(1f, 1f, 1f, w.Alpha));
                else
                    DrawTex(icons, vw, vh, w.Texture, w.Rect, t,
                        new Vector4(1f, 1f, 1f, w.Alpha), w.Uv ?? FullUv);
                continue;
            }
            if (string.IsNullOrEmpty(w.Texture)) continue;
            var texName = w.Texture;
            if (string.Equals(PressedName, w.Name, StringComparison.Ordinal) && w.DownTexture is not null)
                texName = w.DownTexture;
            else if (string.Equals(HoveredName, w.Name, StringComparison.Ordinal) && w.HoverTexture is not null)
                texName = w.HoverTexture;
            DrawTex(icons, vw, vh, texName, w.Rect, t,
                new Vector4(1f, 1f, 1f, w.Alpha), w.Uv ?? FullUv);
        }
        // Active quick-slot selection frame on top of its slot.
        if (activeSlot >= 0 && activeSlot < 4)
        {
            string parent = $"button_slot_{activeSlot + 1}_1";
            var sel = _awp.Widgets.FirstOrDefault(w => w.Kind == Ds2UiWidgetKind.SelectionTexture
                && string.Equals(w.ParentName, parent, StringComparison.OrdinalIgnoreCase));
            if (sel is not null)
                DrawTex(icons, vw, vh, sel.Texture, sel.Rect, t,
                    new Vector4(1f, 1f, 1f, sel.Alpha), sel.Uv ?? FullUv);
        }
    }

    void DrawAwpPortrait(IconRenderer icons, int vw, int vh, Ds2UiTransform t,
        Ds2UiWidget w, GlTexture? portrait)
    {
        if (portrait is null) return;
        var r = t.Map(w.Rect);
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int ww = (int)MathF.Round(r.Width), hh = (int)MathF.Round(r.Height);
        if (ww <= 0 || hh <= 0) return;
        var uv = portrait.ContentUv;
        icons.DrawIcon(vw, vh, portrait, x, y, ww, hh, White, uv.X, uv.Y, uv.Z, uv.W);
    }

    static bool IsPlayerAwpWidget(Ds2UiWidget w)
    {
        if (!w.HasGroup("character_1")) return false;
        for (int n = 2; n <= 6; n++)
            if (w.HasGroup("character_" + n)) return false;
        return true;
    }

    bool IsPowerWidget(Ds2UiWidget w)
    {
        var cur = w;
        for (int i = 0; i < 12 && cur is not null; i++)
        {
            if (cur.Name.StartsWith("radio_button_power_", StringComparison.Ordinal)
                || cur.Name.StartsWith("menu_button_power_", StringComparison.Ordinal)
                || cur.Name.StartsWith("power_flash_", StringComparison.Ordinal)
                || cur.Name.StartsWith("power_slot_vacant_", StringComparison.Ordinal)) return true;
            if (string.IsNullOrEmpty(cur.ParentName)
                || !_awpByName.TryGetValue(cur.ParentName, out cur)) return false;
        }
        return false;
    }

    bool AwpWidgetVisible(Ds2UiWidget w)
    {
        if (!w.Visible) return false;
        if (w.Name.StartsWith("window_enchantment", StringComparison.OrdinalIgnoreCase)) return false;
        if (w.Name.StartsWith("awp_skill_up_1", StringComparison.Ordinal)) return false;
        if (w.Name == "window_tombstone_1") return false; // no death state wired here
        if (w.Name.StartsWith("awp_portrait_health_warning_1", StringComparison.Ordinal)) return false;
        if (w.Name.StartsWith("awp_portrait_unconscious_1", StringComparison.Ordinal)) return false;
        if (w.Name.StartsWith("awp_portrait_rollover_1", StringComparison.Ordinal))
            return string.Equals(HoveredName, "awp_itemslot_portrait_1", StringComparison.Ordinal);
        if (w.Name.StartsWith("window_slot_rollover_", StringComparison.Ordinal)
            || w.Name.StartsWith("window_slot_equipment_rollover_", StringComparison.Ordinal))
        {
            var root = FindActionAncestor(_awp, w);
            return root is not null && string.Equals(HoveredName, root.Name, StringComparison.Ordinal);
        }
        return true;
    }

    static bool TrySlotIndex(string name, out int slot)
    {
        slot = -1;
        if (!name.StartsWith("button_slot_", StringComparison.Ordinal)) return false;
        var rest = name["button_slot_".Length..];
        int us = rest.IndexOf('_');
        if (us <= 0 || !int.TryParse(rest[..us], out int n)) return false;
        slot = n - 1;
        return true;
    }
}
