using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2CharacterScreenTests
{
    const int Vw = 1280, Vh = 720;

    static (float X, float Y) P(float ax, float ay)
    {
        var xf = Ds2CharacterScreen.Transform(Vw, Vh);
        var p = xf.Map(new Ds2UiRect(ax, ay, ax, ay));
        return (p.X0, p.Y0);
    }

    static Ds2CharacterHit HitAt(Ds2CharacterScreen s, float ax, float ay,
        Ds2CharacterState? state = null, IReadOnlyList<LootEntry>? inv = null,
        Func<string, (int W, int H)>? grid = null)
    {
        var (x, y) = P(ax, ay);
        return s.Hit(Vw, Vh, x, y, state, inv, grid);
    }

    static Ds2CharacterClick? Click(Ds2CharacterScreen s, float ax, float ay,
        Ds2CharacterState? state = null, IReadOnlyList<LootEntry>? inv = null,
        Func<string, (int W, int H)>? grid = null)
    {
        var (x, y) = P(ax, ay);
        s.OnMouseMove(Vw, Vh, x, y, state, inv, grid);
        s.OnMouseDown(Vw, Vh, x, y, state, inv, grid);
        return s.OnMouseUp(Vw, Vh, x, y, state, inv, grid);
    }

    [Fact]
    public void LoadsAllDs2CharacterDocumentsAndNestedControls()
    {
        var s = Ds2CharacterFixtures.CreateScreen();
        Assert.Equal(11, s.HeaderTabWidgets);
        Assert.Equal(10, s.HeaderBarWidgets);
        Assert.Equal(16, s.MainTabWidgets);
        Assert.Equal(2, s.InventoryWidgets);
        Assert.True(s.SkillsWidgets > 10);
        Assert.True(s.SpellBookWidgets > 40);
        Assert.Equal(3, s.Paperdoll.Slots.Count);
        Assert.Equal("helmet", s.Paperdoll.Find("helmet")!.Value.Key);
        Assert.Equal("hand_1", s.Paperdoll.Find("hand_1")!.Value.Key);
        Assert.Equal("spellbook", s.Paperdoll.Find("spellbook")!.Value.Key);
        Assert.Equal(10, Ds2SpellBookPanel.SlotCount);
        Assert.Equal(5, s.Inventory.Spec.Columns);
        Assert.Equal(13, s.Inventory.Spec.Rows);
        Assert.Equal(new Ds2UiRect(366, 132, 526, 548), s.Inventory.Spec.Rect);
        Assert.Equal(2, s.PaperdollPositions.Entries.Count);
        Assert.Equal(6, s.Documents.Count());
    }

    [Fact]
    public void HeaderTabsSwitchAndReportCommands()
    {
        var s = Ds2CharacterFixtures.CreateScreen();
        Assert.Equal(Ds2CharacterTab.Inventory, s.Tab);
        var click = Click(s, 365.5f, 71f);
        Assert.NotNull(click);
        Assert.Equal(Ds2CharacterCommand.SelectTab, click!.Value.Command);
        Assert.Equal("button_spells_tab", click.Value.Widget);
        Assert.Equal(Ds2CharacterTab.SpellBook, s.Tab);

        click = Click(s, 473.5f, 71f);
        Assert.Equal("button_specialities_tab", click!.Value.Widget);
        Assert.Equal(Ds2CharacterTab.Specialties, s.Tab);

        click = Click(s, 244f, 118f);
        Assert.Equal(Ds2CharacterCommand.SelectSkillTab, click!.Value.Command);
        Assert.Equal("tab_melee", click.Value.Widget);
        Assert.Equal(0, click.Value.Index);
        click = Click(s, 487f, 118f);
        Assert.Equal("tab_nmagic", click!.Value.Widget);
        Assert.Equal(2, click.Value.Index);

        click = Click(s, 293.5f, 517.5f);
        Assert.Equal(Ds2CharacterCommand.ConfirmSkills, click!.Value.Command);
        click = Click(s, 245f, 198f);
        Assert.Equal(Ds2CharacterCommand.TechPower, click!.Value.Command);
        Assert.Equal(0, click.Value.Index);
    }

    [Fact]
    public void HitTestsPaperdollInventoryAndHeaderWidgets()
    {
        var s = Ds2CharacterFixtures.CreateScreen();
        var helmet = HitAt(s, 283.5f, 157.5f);
        Assert.Equal(Ds2CharacterHitKind.PaperdollSlot, helmet.Kind);
        Assert.Equal("helmet", helmet.Slot);

        var book = HitAt(s, 245f, 112f);
        Assert.Equal("spellbook", book.Slot);

        var inv = new[] { new LootEntry("", "item_a") };
        var cell0 = HitAt(s, 382f, 148f, null, inv, _ => (1, 1));
        Assert.Equal(Ds2CharacterHitKind.InventoryItem, cell0.Kind);
        Assert.Equal(0, cell0.Index);

        var state = new Ds2CharacterState();
        Assert.Equal(Ds2CharacterCommand.Close, Click(s, 505f, 26f, state)!.Value.Command);
        Assert.Equal(Ds2CharacterCommand.GoldTransfer, Click(s, 481f, 113f, state)!.Value.Command);
        Assert.Equal(Ds2CharacterCommand.ArrangeInventory, Click(s, 512f, 114f, state)!.Value.Command);
        Assert.Equal(Ds2CharacterCommand.ShowCharacterModel,
            Click(s, 323f, 112f, state)!.Value.Command);
        state.CharacterModelView = true;
        Assert.Equal(Ds2CharacterCommand.ShowEquipment,
            Click(s, 323f, 112f, state)!.Value.Command);
        state.DisbandVisible = false;
        Assert.Equal(Ds2CharacterHitKind.None, HitAt(s, 228f, 26f, state).Kind);
    }

    [Fact]
    public void SpellBookSlotsHitTestByIndexAndSection()
    {
        var s = Ds2CharacterFixtures.CreateScreen();
        s.SetTab(Ds2CharacterTab.SpellBook);
        var hit = HitAt(s, 280f, 201f);
        Assert.Equal(Ds2CharacterHitKind.SpellSlot, hit.Kind);
        Assert.Equal(0, hit.Index);
        Assert.Equal(Ds2SpellSection.Active, Ds2SpellBookPanel.SectionOf(hit.Index));
        Assert.Equal(Ds2SpellSection.Autocast, Ds2SpellBookPanel.SectionOf(4));
        Assert.Equal(Ds2SpellSection.Reserve, Ds2SpellBookPanel.SectionOf(9));
        var click = Click(s, 280f, 201f);
        Assert.Equal(Ds2CharacterCommand.SpellSlot, click!.Value.Command);
        Assert.Equal(0, click.Value.Index);
    }
}

