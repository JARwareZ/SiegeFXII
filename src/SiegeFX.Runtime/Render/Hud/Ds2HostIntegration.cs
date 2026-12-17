using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Runtime.Render;

public sealed partial class RenderHost
{
    private Hud.Ds2CharacterScreen? _ds2Character;
    private Hud.Ds2JournalScreen? _ds2Journal;
    private Hud.Ds2DialogueScreen? _ds2Dialogue;
    private Hud.Ds2StoreScreen? _ds2Store;
    private string _ds2DialogueKey = "";
    private bool _ds2DialogueMuted;
    private Ds2SkillPage _ds2SkillPage = Ds2SkillPage.Melee;
    private bool _ds2CharacterModelView;

    private bool Ds2CharacterUiReady =>
        UsesDs2Hud && _ds2Character is not null && EnsureDs2PanelRenderer() is not null;

    private void CloseDs2CharacterScreens()
    {
        _charPanelOpen = false;
        _inventoryOpen = false;
        _spellBookOpen = false;
        _openInventoryMembers.Clear();
        _ds2Character?.SetTab(Ds2CharacterTab.Inventory);
    }

    private string? _ds2PartyHoverWidget;

    private IEnumerable<(int PartyIndex, int Member)> Ds2OpenPartyMembers() =>
        _openInventoryMembers.OrderBy(x => x).Select(x => (x, Math.Max(0, x - 1)));

    private bool Ds2TryPartyHit(int vw, int vh, float px, float py,
        out int partyIndex, out Ds2PartyInventoryHit hit)
    {
        hit = default;
        partyIndex = 0;
        if (_ds2Character is null || !_inventoryOpen) return false;
        foreach (var (pidx, member) in Ds2OpenPartyMembers())
        {
            var items = GetMemberInventory(pidx);
            var h = _ds2Character.Party.Hit(false, member, vw, vh, px, py,
                items, TryGetItemGridSize);
            if (h.Kind == Ds2PartyInventoryHitKind.None) continue;
            partyIndex = pidx;
            hit = h;
            return true;
        }
        return false;
    }

    private void DrawDs2PartyInventoryTiles(int vw, int vh)
    {
        if (_ds2Character is null || _iconRenderer is null || !_inventoryOpen
            || _ds2PanelRenderer is null) return;
        foreach (var (pidx, member) in Ds2OpenPartyMembers())
        {
            var actor = _party.FirstOrDefault(m => m.PartyIndex == pidx);
            if (actor is null) continue;
            _ds2Character.Party.DrawMember(_ds2PanelRenderer, _iconRenderer, _textRenderer,
                vw, vh, mini: false, member: member, memberName: ResolveMemberName(actor),
                portrait: ResolveMemberPortrait(actor.Actor.Template),
                items: GetMemberInventory(pidx), itemIcon: TryGetItemIcon,
                gridSize: TryGetItemGridSize, hoverWidget: _ds2PartyHoverWidget);
        }
    }

    private bool Ds2PartyMouseDown(int vw, int vh, float px, float py)
    {
        if (!Ds2TryPartyHit(vw, vh, px, py, out int pidx, out var hit)) return false;
        int member = Math.Max(0, pidx - 1);
        var items = GetMemberInventory(pidx);
        switch (hit.Kind)
        {
            case Ds2PartyInventoryHitKind.Close:
                _openInventoryMembers.Remove(pidx);
                _audio?.Play(SfxGuiInventory);
                return true;
            case Ds2PartyInventoryHitKind.Sort:
                _ds2Character!.Party.MemberGrid(false, member).Arrange(items, TryGetItemGridSize);
                _audio?.Play(SfxGuiPrompt);
                return true;
            case Ds2PartyInventoryHitKind.Portrait:
                _paperdollTargetIndex = pidx;
                _ds2Character!.SetTab(Ds2CharacterTab.Inventory);
                _audio?.Play(SfxGuiInventory);
                return true;
            case Ds2PartyInventoryHitKind.Grid:
                _ds2Character!.Party.MemberGrid(false, member)
                    .OnMouseDown(vw, vh, px, py, items, TryGetItemGridSize);
                return true;
            default:
                return false;
        }
    }

    private bool Ds2PartyMouseUp(int vw, int vh, float px, float py)
    {
        if (_ds2Character is null || !_inventoryOpen) return false;
        foreach (var (pidx, member) in Ds2OpenPartyMembers())
        {
            var grid = _ds2Character.Party.MemberGrid(false, member);
            if (!grid.IsDragging) continue;
            grid.OnMouseUp(vw, vh, px, py, GetMemberInventory(pidx), TryGetItemGridSize);
            return true;
        }
        return false;
    }

    private void Ds2PartyMouseMove(int vw, int vh, float px, float py)
    {
        if (Ds2TryPartyHit(vw, vh, px, py, out _, out var hit))
            _ds2PartyHoverWidget = hit.Kind == Ds2PartyInventoryHitKind.Grid ? null : hit.Widget;
        else
            _ds2PartyHoverWidget = null;
    }

    private void CloseVendorPanels()
    {
        _vendor.Close();
        _ds2Store?.Close();
    }

    /// <summary>Sell every backpack item at the existing half-value
    /// ResolveSellPrice rule, mirroring the single-item trade mutations.</summary>
    private void ApplyVendorSellAll()
    {
        if (_progression is null) return;
        var inv = ActiveInventory;
        if (inv.Count == 0) return;
        long total = 0;
        int sold = 0;
        for (int i = inv.Count - 1; i >= 0; i--)
        {
            long price = Hud.VendorPanel.ResolveSellPrice(inv[i].Reference);
            inv.RemoveAt(i);
            _inventoryPanel.NotifyItemRemoved(i);
            _ds2Character?.Inventory.NotifyItemRemoved(i);
            total += price;
            sold++;
        }
        if (total > 0) _progression.CreditGold(total);
        if (_player is not null)
            RegisterAndPlayVoiceCue("s_e_gui_put_down_gold", _player.CurrentTransform.Translation);
        Console.WriteLine($"trade: sold all {sold} item(s) for {total}g (gold now {_progression.Gold})");
    }

    private Ds2DialogueState SyncDs2DialogueState()
    {
        var state = Ds2HostAdapters.BuildDialogueState(_dialogue, _ds2DialogueMuted);
        if (!_dialogue.IsOpen)
        {
            _ds2DialogueKey = "";
            return state;
        }
        var key = _dialogue.ConversationKey;
        if (_ds2DialogueKey != key)
        {
            _ds2Dialogue?.Open(state);
            _ds2DialogueKey = key;
        }
        else _ds2Dialogue?.Update(state);
        return state;
    }

    private void ApplyDs2DialogueResult(Ds2DialogueResult result)
    {
        if (result.IsNone) return;
        switch (result.Action)
        {
            case Ds2DialogueAction.Advance:
                _dialogue.AdvanceFromUi();
                break;
            case Ds2DialogueAction.End:
            case Ds2DialogueAction.Close:
            case Ds2DialogueAction.Stop:
                _dialogue.Close();
                break;
            case Ds2DialogueAction.SelectReply:
                if (_dialogue.VisibleNode is { IsChoiceFork: true })
                {
                    if (result.ReplyIndex == 0) _dialogue.AcceptNode();
                    else if (result.ReplyIndex == 1) _dialogue.DeclineNode();
                }
                else _dialogue.AdvanceFromUi();
                break;
            case Ds2DialogueAction.Replay:
                _dialogue.ResetDialogue();
                break;
            case Ds2DialogueAction.ToggleSound:
                _ds2DialogueMuted = !_ds2DialogueMuted;
                break;
            case Ds2DialogueAction.Options:
                if (!_optionsMenu.IsOpen) OpenOptionsMenu();
                break;
        }
        if (!_dialogue.IsOpen) _ds2DialogueKey = "";
    }

    private void CloseDs2Journal()
    {
        _questLogOpen = false;
        _ds2Journal?.ConsumeCloseRequest();
    }

    private void OpenDs2JournalIfReady()
    {
        if (!UsesDs2Hud || EnsureDs2PanelRenderer() is null || _ds2Journal is null) return;
        _ds2Journal.Open();
    }

    private void HandleDs2CharacterClick(Ds2CharacterClick click)
    {
        switch (click.Command)
        {
            case Ds2CharacterCommand.Close:
                _charPanelOpen = false;
                _inventoryOpen = false;
                _spellBookOpen = false;
                _openInventoryMembers.Clear();
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.Disband:
                if (_paperdollTargetIndex > 0)
                {
                    SetPartySelection(_paperdollTargetIndex);
                    DisbandSelectedFollowers();
                    _charPanelOpen = _inventoryOpen = _spellBookOpen = false;
                }
                break;
            case Ds2CharacterCommand.GoldTransfer:
                Console.WriteLine("[ds2-ui] gold transfer requested");
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.ArrangeInventory:
                _ds2Character?.Inventory.Arrange(ActiveInventory, TryGetItemGridSize);
                _audio?.Play(SfxGuiPrompt);
                break;
            case Ds2CharacterCommand.ShowCharacterModel:
                _ds2CharacterModelView = true;
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.ShowEquipment:
                _ds2CharacterModelView = false;
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.SelectTab:
                _charPanelOpen = true;
                if (click.Widget == "button_spells_tab") _spellBookOpen = true;
                else if (click.Widget == "button_equipment_tab") _inventoryOpen = true;
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.SelectSkillTab:
                _ds2SkillPage = click.Slot switch
                {
                    "ranged" => Ds2SkillPage.Ranged,
                    "nature" => Ds2SkillPage.NatureMagic,
                    "combat" => Ds2SkillPage.CombatMagic,
                    _ => Ds2SkillPage.Melee,
                };
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.ConfirmSkills:
            case Ds2CharacterCommand.ResetSkills:
            case Ds2CharacterCommand.TechPower:
                Console.WriteLine($"[ds2-ui] character action {click.Command} ({click.Widget})");
                _audio?.Play(SfxGuiInventory);
                break;
            case Ds2CharacterCommand.EquipmentSlot:
                if (click.Slot is { } slot
                    && Ds2HostAdapters.Ds1PaperdollSlotFor(slot) is { } ds1Slot)
                    TryPaperdollSlotClick(ds1Slot);
                break;
            case Ds2CharacterCommand.SpellSlot:
                HandleDs2SpellSlotClick(click.Index);
                break;
        }
    }

    private void HandleDs2SpellSlotClick(int index)
    {
        if (_playerSpellbook is null || index < 0 || _paperdollTargetIndex != 0) return;
        var (kind, idx) = Ds2HostAdapters.Ds1SpellSlotFor(index);
        var source = kind switch
        {
            Hud.SpellBookPanel.SlotKind.Active1 => CursorScrollSource.SpellbookActive1,
            Hud.SpellBookPanel.SlotKind.Active2 => CursorScrollSource.SpellbookActive2,
            _ => CursorScrollSource.SpellbookPlaced,
        };
        if (_cursorScroll is null)
        {
            var spell = ReadSpellbookSlot(_playerSpellbook, kind, idx);
            if (spell is null) return;
            BeginScrollDrag(spell, source, idx);
            ClearSpellbookSlot(kind, idx);
            _audio?.Play(SfxGuiPickup);
            Console.WriteLine($"  scroll drag: pickup {spell.Name} from ds2 slot {index}");
            return;
        }
        var dropping = _cursorScroll;
        if (source == _cursorScrollSource && idx == _cursorScrollSourceIndex
            && _cursorScrollOwner == 0)
        {
            RestoreToSource(dropping);
            ClearScrollDrag();
            _audio?.Play(SfxGuiPutDownScroll);
            return;
        }
        var displaced = ReadSpellbookSlot(_playerSpellbook, kind, idx);
        if (displaced is null && BookContainsSpell(_playerSpellbook, dropping.Name))
        {
            AddGameMessage("That spell is already in this book.");
            _audio?.Play(SfxGuiInventory);
            return;
        }
        WriteSpellbookSlot(kind, idx, dropping);
        if (displaced is not null) RestoreToSource(displaced);
        else ClearSpellbookSlot(_cursorScrollSource, _cursorScrollSourceIndex);
        ClearScrollDrag();
        _audio?.Play(SfxGuiPutDownScroll);
    }
}
