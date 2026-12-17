using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2CharacterScreen
{
    public Ds2CharacterHit OnMouseMove(int vw, int vh,
        float px, float py, Ds2CharacterState? state = null,
        IReadOnlyList<LootEntry>? inventory = null,
        Func<string, (int W, int H)>? gridSize = null)
    {
        var hit = Hit(vw, vh, px, py, state, inventory, gridSize);
        HoverName = hit.Kind == Ds2CharacterHitKind.Widget ? hit.Widget : null;
        HoverSlot = hit.Kind == Ds2CharacterHitKind.PaperdollSlot ? hit.Slot : null;
        HoverInventoryItem = hit.Kind == Ds2CharacterHitKind.InventoryItem ? hit.Index : -1;
        HoverSpellSlot = hit.Kind == Ds2CharacterHitKind.SpellSlot ? hit.Index : -1;
        return hit;
    }

    public Ds2CharacterHit OnMouseDown(int vw, int vh,
        float px, float py, Ds2CharacterState? state = null,
        IReadOnlyList<LootEntry>? inventory = null,
        Func<string, (int W, int H)>? gridSize = null)
    {
        var hit = Hit(vw, vh, px, py, state, inventory, gridSize);
        _pressed = hit;
        PressedName = hit.Kind == Ds2CharacterHitKind.Widget ? hit.Widget : null;
        return hit;
    }

    public Ds2CharacterClick? OnMouseUp(int vw, int vh,
        float px, float py, Ds2CharacterState? state = null,
        IReadOnlyList<LootEntry>? inventory = null,
        Func<string, (int W, int H)>? gridSize = null)
    {
        var hit = Hit(vw, vh, px, py, state, inventory, gridSize);
        var pressed = _pressed;
        _pressed = default;
        PressedName = null;
        if (hit.Kind == Ds2CharacterHitKind.None || hit != pressed) return null;
        return BuildClick(hit);
    }

    Ds2CharacterClick BuildClick(Ds2CharacterHit hit)
    {
        switch (hit.Kind)
        {
            case Ds2CharacterHitKind.PaperdollSlot:
                return new Ds2CharacterClick(Ds2CharacterCommand.EquipmentSlot,
                    hit.Widget, "equip_slot", hit.Slot);
            case Ds2CharacterHitKind.SpellSlot:
                return new Ds2CharacterClick(Ds2CharacterCommand.SpellSlot,
                    hit.Widget, "spell_slot", hit.Slot, hit.Index);
            case Ds2CharacterHitKind.InventoryItem:
                return new Ds2CharacterClick(Ds2CharacterCommand.InventoryItem,
                    "", "inventory_item", null, hit.Index);
            case Ds2CharacterHitKind.Widget:
                return BuildWidgetClick(hit.Widget, hit.Action);
            default:
                return new Ds2CharacterClick(Ds2CharacterCommand.None, hit.Widget, hit.Action);
        }
    }

    Ds2CharacterClick BuildWidgetClick(string widget, string? action)
    {
        switch (widget)
        {
            case "button_close":
                return new Ds2CharacterClick(Ds2CharacterCommand.Close, widget, action);
            case "button_disband":
                return new Ds2CharacterClick(Ds2CharacterCommand.Disband, widget, action);
            case "button_gold":
                return new Ds2CharacterClick(Ds2CharacterCommand.GoldTransfer, widget, action);
            case "button_sort":
                return new Ds2CharacterClick(Ds2CharacterCommand.ArrangeInventory, widget, action);
            case "button_view_character":
                return new Ds2CharacterClick(Ds2CharacterCommand.ShowCharacterModel, widget, action);
            case "button_view_gear":
                return new Ds2CharacterClick(Ds2CharacterCommand.ShowEquipment, widget, action);
            case "button_equipment_tab":
                SetTab(Ds2CharacterTab.Inventory);
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectTab, widget, action);
            case "button_spells_tab":
                SetTab(Ds2CharacterTab.SpellBook);
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectTab, widget, action);
            case "button_specialities_tab":
                SetTab(Ds2CharacterTab.Specialties);
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectTab, widget, action);
            case "tab_melee":
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectSkillTab, widget, action, "melee", 0);
            case "tab_ranged":
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectSkillTab, widget, action, "ranged", 1);
            case "tab_nmagic":
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectSkillTab, widget, action, "nature", 2);
            case "tab_cmagic":
                return new Ds2CharacterClick(Ds2CharacterCommand.SelectSkillTab, widget, action, "combat", 3);
            case "button_confirm":
                return new Ds2CharacterClick(Ds2CharacterCommand.ConfirmSkills, widget, action);
            case "button_reset":
                return new Ds2CharacterClick(Ds2CharacterCommand.ResetSkills, widget, action);
        }
        if (widget.StartsWith("button_tech_", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(widget["button_tech_".Length..], out int tech))
            return new Ds2CharacterClick(Ds2CharacterCommand.TechPower, widget, action, null, tech - 1);
        return new Ds2CharacterClick(Ds2CharacterCommand.None, widget, action);
    }
}
