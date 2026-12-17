using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed record Ds2SpellSlotLayout(
    int Index, Ds2SpellSection Section, Ds2UiRect RowRect, Ds2UiRect IconRect,
    Ds2UiRect TextRect, string TextWidget, string? FontType, bool CenterHeight);

/// <summary>DS2 character_spellbook_tab.gas layout: 4 active spells, 2 autocast
/// and 4 reserve slots driven by b_gui_ig_m2_spellsback-01, with host-supplied
/// runtime SpellTemplates/icons drawn into the authored slot rows.</summary>
internal sealed class Ds2SpellBookPanel
{
    public const int SlotCount = 10;
    readonly Ds2PanelDocument _doc;
    public IReadOnlyList<Ds2SpellSlotLayout> Slots { get; }
    public Ds2PanelWidget? NoBookWidget { get; }
    public Ds2PanelWidget? EditWidget { get; }

    public Ds2SpellBookPanel(Ds2PanelDocument spellbookDoc)
    {
        _doc = spellbookDoc;
        var slots = new List<Ds2SpellSlotLayout>();
        for (int n = 1; n <= SlotCount; n++)
        {
            var row = spellbookDoc.Find($"spell_slot_{n}")
                      ?? spellbookDoc.Find($"spell_item_{n}") ?? spellbookDoc.Find($"spell_icon_select_{n}");
            if (row is null) continue;
            var icon = spellbookDoc.Find($"spell_item_{n}")
                       ?? spellbookDoc.Find($"spell_icon_select_{n}") ?? row;
            var textWidget = spellbookDoc.Find($"text_box_spell_{n}");
            var textRect = textWidget?.Rect ?? row.Rect;
            var section = n <= 4 ? Ds2SpellSection.Active
                : n <= 6 ? Ds2SpellSection.Autocast : Ds2SpellSection.Reserve;
            slots.Add(new Ds2SpellSlotLayout(n - 1, section, row.Rect, icon.Rect,
                textRect, textWidget?.Name ?? "", textWidget?.FontType,
                textWidget?.CenterHeight ?? true));
        }
        Slots = slots;
        NoBookWidget = spellbookDoc.Find("window_spellbook_disable");
        EditWidget = spellbookDoc.Find("edit_spellbook");
    }

    public int SlotWidgetCount => Slots.Count;
    public int WidgetCount => _doc.Widgets.Count;

    public int HitSlot(int vw, int vh, float px, float py)
    {
        var xf = Ds2UiTransform.Fit(vw, vh);
        for (int i = Slots.Count - 1; i >= 0; i--)
            if (xf.Map(Slots[i].RowRect).Contains(px, py)) return Slots[i].Index;
        return -1;
    }

    public static Ds2SpellSection SectionOf(int index) =>
        index <= 3 ? Ds2SpellSection.Active
            : index <= 5 ? Ds2SpellSection.Autocast : Ds2SpellSection.Reserve;

    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, IReadOnlyList<SpellTemplate?>? spells, Ds2CharacterState state,
        Func<SpellTemplate, GlTexture?>? resolveIcon, string? hoverWidget, string? pressedWidget,
        bool hasBook, string? title)
    {
        if (icons is null) return;
        var xf = Ds2UiTransform.Fit(vw, vh);
        var hide = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "edit_spellbook", "window_spellbook_disable", "text_no_book" };
        foreach (var s in Slots) hide.Add(s.TextWidget);
        var docState = new Ds2PanelState
        {
            HoverName = hoverWidget,
            PressedName = pressedWidget,
            Visible = w => !hide.Contains(w.Name) && w.Visible,
        };
        r.DrawDocument(icons, text, null, _doc, vw, vh, docState);

        if (EditWidget is not null && text is not null)
        {
            string label = title ?? EditWidget.Text ?? "Spell Book";
            Ds2CharacterDraw.DrawText(text, vw, vh, EditWidget, xf.Map(EditWidget.Rect),
                label, Ds2CharacterDraw.White, xf.Scale);
        }

        var nature = new Vector4(67f / 255f, 202f / 255f, 131f / 255f, 1f);
        var combat = new Vector4(234f / 255f, 169f / 255f, 53f / 255f, 1f);
        float inset = MathF.Max(1f, MathF.Round(2f * xf.Scale));
        foreach (var slot in Slots)
        {
            if (!hasBook || spells is null || slot.Index >= spells.Count) continue;
            var spell = spells[slot.Index];
            if (spell is null) continue;
            var icon = resolveIcon?.Invoke(spell);
            if (icon is not null)
                Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, icon, xf.Map(slot.IconRect), inset);
            if (text is null) continue;
            string label = string.IsNullOrEmpty(spell.ScreenName) ? spell.Name : spell.ScreenName;
            var tw = new Ds2PanelWidget
            {
                Name = slot.TextWidget, Kind = Ds2PanelKind.TextBox,
                FontType = slot.FontType ?? Ds2PanelRenderer.DefaultFont,
                Justify = "center", CenterHeight = slot.CenterHeight,
            };
            Ds2CharacterDraw.DrawText(text, vw, vh, tw, xf.Map(slot.TextRect),
                label, spell.IsNatureMagic ? nature : combat, xf.Scale);
        }

        if (!hasBook && NoBookWidget is not null)
        {
            var overlay = new Ds2PanelState
            {
                Visible = w => w.Name is "window_spellbook_disable" or "text_no_book",
            };
            r.DrawDocument(icons, text, null, _doc, vw, vh, overlay);
        }
    }

    public IEnumerable<Ds2PanelDocument> Documents { get { yield return _doc; } }
}
