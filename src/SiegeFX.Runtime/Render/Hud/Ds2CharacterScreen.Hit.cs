using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    public Ds2CharacterHit Hit(int vw, int vh, float px, float py,
        Ds2CharacterState? state = null,
        IReadOnlyList<SiegeFX.Core.Actors.LootEntry>? inventory = null,
        Func<string, (int W, int H)>? gridSize = null)
    {
        var xf = Transform(vw, vh);
        bool modelView = state?.CharacterModelView ?? false;
        bool disbandVisible = state?.DisbandVisible ?? true;
        if (Tab == Ds2CharacterTab.Inventory)
        {
            int item = Inventory.TryHitTestItem(vw, vh, px, py,
                inventory ?? Array.Empty<SiegeFX.Core.Actors.LootEntry>(), gridSize);
            if (item >= 0)
                return new Ds2CharacterHit(Ds2CharacterHitKind.InventoryItem, Index: item);
            string? slot = Paperdoll.HitSlot(vw, vh, px, py);
            if (slot is not null)
                return new Ds2CharacterHit(Ds2CharacterHitKind.PaperdollSlot,
                    Widget: "itemslot_" + slot, Slot: slot);
            var barHit = HitWidget(_bar, xf, px, py, w => w.IsActionable
                && (w.Name switch
                {
                    "button_gold" or "button_sort" => true,
                    "button_view_character" => !modelView,
                    "button_view_gear" => modelView,
                    _ => false,
                }));
            if (barHit is not null) return WidgetHit(barHit);
        }
        else if (Tab == Ds2CharacterTab.Specialties)
        {
            var skillHit = HitWidget(_skills, xf, px, py, w => w.IsActionable
                && (w.Name is "button_confirm" or "button_reset"
                    or "tab_melee" or "tab_ranged" or "tab_cmagic" or "tab_nmagic"
                    || w.Name.StartsWith("button_tech_", StringComparison.OrdinalIgnoreCase)));
            if (skillHit is not null) return WidgetHit(skillHit);
        }
        else
        {
            int spell = SpellBook.HitSlot(vw, vh, px, py);
            if (spell >= 0)
                return new Ds2CharacterHit(Ds2CharacterHitKind.SpellSlot,
                    Widget: $"spell_slot_{spell + 1}", Slot: $"spell_{spell + 1}", Index: spell);
        }
        var headerHit = HitWidget(_tabs, xf, px, py, w => w.IsActionable
            && (w.Name is "button_close" or "button_disband" or "button_equipment_tab"
                or "button_spells_tab" or "button_specialities_tab")
            && (w.Name != "button_disband" || disbandVisible));
        if (headerHit is not null) return WidgetHit(headerHit);
        return default;
    }

    static Ds2PanelWidget? HitWidget(Ds2PanelDocument doc, Ds2UiTransform xf,
        float px, float py, Func<Ds2PanelWidget, bool> predicate)
    {
        for (int i = doc.Widgets.Count - 1; i >= 0; i--)
        {
            var w = doc.Widgets[i];
            if (!predicate(w)) continue;
            if (xf.Map(w.Rect).Contains(px, py)) return w;
        }
        return null;
    }

    static Ds2CharacterHit WidgetHit(Ds2PanelWidget w) =>
        new(Ds2CharacterHitKind.Widget, w.Name, w.Action);
}
