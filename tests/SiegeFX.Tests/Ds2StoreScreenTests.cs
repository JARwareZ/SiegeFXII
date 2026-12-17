using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2StoreScreenTests
{
    [Fact]
    public void ParsesStoreGasTabsAndMapsStockSlots()
    {
        var old = VendorPanel.IsPotion;
        try
        {
            VendorPanel.IsPotion = r => r.Contains("potion");
            var doc = Ds2StoreFixtures.Doc();
            Assert.Equal(new Ds2UiRect(536, 131, 792, 547),
                Ds2PanelRenderer.Transform(doc, 800, 600).Map(doc.Find("gridbox_store")!.Rect));
            Assert.Equal("b_gui_ig_m_shop_tab-up", doc.Find("tab_item_1")!.CheckedTexture);
            var screen = Ds2StoreFixtures.Screen();
            Assert.Equal("Melee Weapons", screen.TabLabel(0));
            Assert.Equal("Miscellaneous", screen.TabLabel(7));
            Assert.Equal(0, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "sword", Slot = "weapons" }));
            Assert.Equal(1, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "bow", Slot = "ranged" }));
            Assert.Equal(2, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "armor1", Slot = "armor" }));
            Assert.Equal(3, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "shield1", Slot = "shields" }));
            Assert.Equal(4, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "spell1", Slot = "magic" }));
            Assert.Equal(6, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "potion_small", Slot = "misc" }));
            Assert.Equal(7, Ds2StoreScreen.DefaultTabFor(
                new VendorStockItem { ItemReference = "rope", Slot = "misc" }));
        }
        finally { VendorPanel.IsPotion = old; }
    }

    [Fact]
    public void PacksBuysTabsSellAllAndClosesOnMappedRects()
    {
        var old = VendorPanel.IsPotion;
        try
        {
            VendorPanel.IsPotion = r => r.Contains("potion");
            var screen = Ds2StoreFixtures.Screen();
            screen.Open(Ds2StoreFixtures.Vendor());
            screen.OnMouseMove(Ds2StoreFixtures.Renderer(), 800, 600, 0, 0);
            Assert.True(screen.IsOpen);
            Assert.Equal(0, screen.SelectedTab);
            Assert.Single(screen.Cells);
            Assert.Equal(new Ds2UiRect(536, 131, 568, 163), screen.Cells[0].Rect);
            Assert.Equal(0, screen.HitStock(800, 600, 552, 147));

            var r = Ds2StoreFixtures.Renderer();
            screen.OnMouseMove(r, 800, 600, 552, 147);
            Assert.Equal(0, screen.HoverStockIndex);
            Assert.True(screen.OnMouseDown(r, 800, 600, 552, 147));
            var buy = screen.OnMouseUp(r, 800, 600, 552, 147);
            Assert.Equal(Ds2StoreAction.Buy, buy.Action);
            Assert.Equal(0, buy.StockIndex);
            Assert.Equal(VendorActionKind.Buy, buy.ToVendorAction().Kind);

            Assert.True(screen.OnMouseDown(r, 800, 600, 616, 72));
            Assert.True(screen.OnMouseUp(r, 800, 600, 616, 72).IsNone);
            Assert.Equal(2, screen.SelectedTab);
            Assert.Equal(3, screen.HitStock(800, 600, 552, 147));

            Assert.Equal(Ds2StoreAction.SellAll, Ds2StoreFixtures.Click(screen, "button_sell_all").Action);
            screen.SellAllEnabled = false;
            Assert.True(Ds2StoreFixtures.Click(screen, "button_sell_all").IsNone);
            Assert.Equal(Ds2StoreAction.Close, Ds2StoreFixtures.Click(screen, "button_close").Action);
            Assert.False(screen.IsOpen);
        }
        finally { VendorPanel.IsPotion = old; }
    }

    [Fact]
    public void PagesFullShelvesAndHandlesKeys()
    {
        var screen = Ds2StoreFixtures.Screen();
        screen.Open(Ds2StoreFixtures.Vendor(120));
        screen.OnMouseMove(Ds2StoreFixtures.Renderer(), 800, 600, 0, 0);
        Assert.Equal(104, screen.Cells.Count);
        Assert.Equal(2, screen.PageCount);
        Assert.True(Ds2StoreFixtures.Click(screen, "button_page_right").IsNone);
        Assert.Equal(1, screen.Page);
        screen.OnMouseMove(Ds2StoreFixtures.Renderer(), 800, 600, 0, 0);
        Assert.Equal(17, screen.Cells.Count);
        Assert.Equal(2, screen.PageCount);
        Assert.Equal(107, screen.HitStock(800, 600, 552, 147));
        Assert.Equal(Ds2StoreAction.None, screen.OnKey(Ds2StoreKey.PageUp, 800, 600).Action);
        Assert.Equal(0, screen.Page);
        screen.OnKey(Ds2StoreKey.Right, 800, 600);
        Assert.Equal(1, screen.SelectedTab);
        screen.OnKey(Ds2StoreKey.Left, 800, 600);
        Assert.Equal(0, screen.SelectedTab);
        Assert.Equal(Ds2StoreAction.Close, screen.OnKey(Ds2StoreKey.Escape, 800, 600).Action);
    }
}
