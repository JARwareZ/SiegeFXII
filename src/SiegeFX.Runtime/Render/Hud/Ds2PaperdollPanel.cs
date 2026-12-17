using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal readonly record struct Ds2PaperdollSlot(
    string Key, string SlotType, Ds2UiRect Rect, string GhostWidget,
    string? BgWidget, bool InHeaderBar);

/// <summary>DS2 paperdoll equipment layout from character_main_tab.gas plus the
/// spellbook slot in character_header_bar.gas. Background silhouettes
/// (b_gui_ig_m_pdoll-up), empty-slot ghosts (b_gui_ig_m_pdoll-openslot-up) and
/// host-resolved equipped item icons are drawn in the authored slots.</summary>
internal sealed class Ds2PaperdollPanel
{
    readonly Ds2PanelDocument _main;
    public IReadOnlyList<Ds2PaperdollSlot> Slots { get; }
    public IReadOnlyList<Ds2PanelWidget> Backgrounds { get; }
    public Ds2PanelWidget? ObjectView { get; }
    public Ds2PanelWidget? HeaderSpellbookGhost { get; }
    public Ds2UiRect Bounds { get; }

    public Ds2PaperdollPanel(Ds2PanelDocument mainTab, Ds2PanelDocument headerBar,
        Ds2GasMeta mainMeta, Ds2GasMeta barMeta)
    {
        _main = mainTab;
        var slots = new List<Ds2PaperdollSlot>();
        foreach (var w in mainTab.Widgets)
        {
            if (!w.Name.StartsWith("itemslot_", StringComparison.OrdinalIgnoreCase)) continue;
            string key = w.Name["itemslot_".Length..];
            string ghost = "ghost_" + w.Name;
            string bg = "bg_" + w.Name;
            var meta = mainMeta.Find(w.Name);
            slots.Add(new Ds2PaperdollSlot(key, meta?.SlotType ?? key,
                w.Rect, ghost, mainTab.Find(bg) is null ? null : bg, false));
        }
        var spell = headerBar.Find("itemslot_spellbook");
        if (spell is not null)
        {
            var smeta = barMeta.Find(spell.Name);
            slots.Add(new Ds2PaperdollSlot("spellbook", smeta?.SlotType ?? "spellbook",
                spell.Rect, "ghost_itemslot_spellbook", null, true));
        }
        Slots = slots;
        Backgrounds = mainTab.Widgets
            .Where(w => w.Name.StartsWith("bg_itemslot_", StringComparison.OrdinalIgnoreCase))
            .ToList();
        ObjectView = mainTab.Find("object_view_paperdoll");
        HeaderSpellbookGhost = headerBar.Find("ghost_itemslot_spellbook");
        Ds2UiRect? bounds = null;
        foreach (var w in mainTab.Widgets)
        {
            if (!w.Name.StartsWith("window_equipment_bg_", StringComparison.OrdinalIgnoreCase)) continue;
            bounds = bounds is null ? w.Rect : Union(bounds.Value, w.Rect);
        }
        Bounds = bounds ?? new Ds2UiRect(201, 131, 366, 552);
    }

    static Ds2UiRect Union(Ds2UiRect a, Ds2UiRect b) =>
        new(MathF.Min(a.X0, b.X0), MathF.Min(a.Y0, b.Y0),
            MathF.Max(a.X1, b.X1), MathF.Max(a.Y1, b.Y1));

    public Ds2PaperdollSlot? Find(string key)
    {
        foreach (var s in Slots)
            if (string.Equals(s.Key, key, StringComparison.OrdinalIgnoreCase)) return s;
        return null;
    }

    public string? HitSlot(int vw, int vh, float px, float py)
    {
        var xf = Ds2UiTransform.Fit(vw, vh);
        for (int i = Slots.Count - 1; i >= 0; i--)
            if (xf.Map(Slots[i].Rect).Contains(px, py)) return Slots[i].Key;
        return null;
    }

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, int vw, int vh,
        Ds2UiTransform xf, Func<string, GlTexture?>? equippedIcon = null,
        GlTexture? modelView = null, bool includeHeaderBarSlot = true)
    {
        if (icons is null) return;
        foreach (var bg in Backgrounds)
        {
            if (bg.Texture is null || bg.Name.EndsWith("spellbook", StringComparison.OrdinalIgnoreCase))
                continue;
            Ds2CharacterDraw.DrawWidgetTexture(r, icons, vw, vh, bg, xf,
                new Vector4(1f, 1f, 1f, bg.Alpha));
        }
        if (modelView is not null && ObjectView is not null)
            Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, modelView, xf.Map(ObjectView.Rect));
        float scale = xf.Scale;
        foreach (var slot in Slots)
        {
            if (slot.InHeaderBar && !includeHeaderBarSlot) continue;
            var tex = equippedIcon?.Invoke(slot.Key);
            if (tex is not null)
            {
                Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, tex,
                    xf.Map(slot.Rect), MathF.Max(1f, 2f * scale));
                continue;
            }
            var ghost = slot.InHeaderBar
                ? HeaderSpellbookGhost
                : _main.Find(slot.GhostWidget);
            if (ghost is not null)
                Ds2CharacterDraw.DrawWidgetTexture(r, icons, vw, vh, ghost, xf,
                    new Vector4(1f, 1f, 1f, ghost.Alpha));
        }
    }
}
