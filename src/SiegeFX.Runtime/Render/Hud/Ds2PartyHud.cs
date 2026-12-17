using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Hud
{
    /// <summary>Renders the DS2 character_awp.gas column for every party row
    /// (character_1..character_6): authored frames, portrait, HP/MP/level bars
    /// and up to four quick-slot icons per member.</summary>
    public void DrawPartyAwp(IconRenderer icons, int vw, int vh,
        IReadOnlyList<Ds2PartyMember> members)
    {
        var layout = Ds2UiLayout.ForHud(vw, vh);
        int rows = Math.Min(members.Count, Ds2PartyLayout.MaxPartyRows);
        for (int row = 1; row <= rows; row++)
        {
            var m = members[row - 1];
            var slotIcons = new[] { m.Slot1, m.Slot2, m.Slot3, m.Slot4 };
            foreach (var w in _awp.Widgets)
            {
                if (!Ds2PartyLayout.IsRowWidget(w, row) || IsPowerWidget(w)) continue;
                if (w.Kind == Ds2UiWidgetKind.SelectionTexture) continue;
                bool? overlay = Ds2PartyLayout.StateOverlayVisible(w, row, m);
                if (overlay is false) continue;
                if (overlay is null && !PartyAwpWidgetVisible(w, row)) continue;
                if (w.Name.StartsWith("awp_itemslot_portrait_", StringComparison.Ordinal))
                {
                    DrawAwpPortrait(icons, vw, vh, layout, w, m.Portrait);
                    continue;
                }
                if (w.Kind == Ds2UiWidgetKind.RadioButton
                    && w.Name.StartsWith("button_slot_", StringComparison.Ordinal)
                    && Ds2PartyLayout.TrySlotIndex(w.Name, out int slot)
                    && slot >= 0 && slot < 4)
                {
                    if (slotIcons[slot] is { } ico)
                    {
                        var r0 = layout.Map(w);
                        int inset = Math.Max(1, (int)MathF.Round(2f * layout.Scale));
                        icons.DrawIcon(vw, vh, ico,
                            (int)MathF.Round(r0.X0) + inset, (int)MathF.Round(r0.Y0) + inset,
                            Math.Max(1, (int)MathF.Round(r0.Width) - 2 * inset),
                            Math.Max(1, (int)MathF.Round(r0.Height) - 2 * inset), White);
                    }
                    continue;
                }
                if (w.Kind == Ds2UiWidgetKind.StatusBar)
                {
                    if (w.Name.Contains("_restore_", StringComparison.Ordinal)) continue;
                    float? frac = w.Name == $"awp_status_health_{row}" ? m.HpFrac
                        : w.Name == $"awp_status_mana_{row}" ? m.MpFrac
                        : w.Name == $"status_bar_level_{row}" ? m.XpFrac : null;
                    if (frac is { } f)
                        DrawClippedTex(icons, vw, vh, w.Texture, w, layout,
                            f, new Vector4(1f, 1f, 1f, w.Alpha));
                    else
                        DrawTex(icons, vw, vh, w.Texture, w, layout,
                            new Vector4(1f, 1f, 1f, w.Alpha));
                    continue;
                }
                if (string.IsNullOrEmpty(w.Texture)) continue;
                var texName = w.Texture;
                if (string.Equals(PressedName, w.Name, StringComparison.Ordinal) && w.DownTexture is not null)
                    texName = w.DownTexture;
                else if (string.Equals(HoveredName, w.Name, StringComparison.Ordinal) && w.HoverTexture is not null)
                    texName = w.HoverTexture;
                DrawTex(icons, vw, vh, texName, w, layout,
                    new Vector4(1f, 1f, 1f, w.Alpha));
            }
            if (m.ActiveSlot is >= 0 and < 4)
            {
                string parent = $"button_slot_{m.ActiveSlot + 1}_{row}";
                var sel = _awp.Widgets.FirstOrDefault(w => w.Kind == Ds2UiWidgetKind.SelectionTexture
                    && string.Equals(w.ParentName, parent, StringComparison.OrdinalIgnoreCase));
                if (sel is not null)
                    DrawTex(icons, vw, vh, sel.Texture, sel, layout,
                        new Vector4(1f, 1f, 1f, sel.Alpha));
            }
        }
    }

    bool PartyAwpWidgetVisible(Ds2UiWidget w, int row)
    {
        if (!w.Visible || Ds2PartyLayout.IsHiddenAwpChrome(w)) return false;
        if (w.Name.StartsWith("awp_portrait_rollover_", StringComparison.Ordinal))
            return string.Equals(HoveredName, $"awp_itemslot_portrait_{row}", StringComparison.Ordinal);
        if (w.Name.StartsWith("window_slot_rollover_", StringComparison.Ordinal)
            || w.Name.StartsWith("window_slot_equipment_rollover_", StringComparison.Ordinal))
        {
            var root = FindActionAncestor(_awp, w);
            return root is not null && string.Equals(HoveredName, root.Name, StringComparison.Ordinal);
        }
        return true;
    }
}
