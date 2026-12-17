using System.Text;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static class Ds2StoreFixtures
{
    internal static string StoreGas()
    {
        var sb = new StringBuilder();
        sb.AppendLine("[t:interface,n:store] {");
        sb.AppendLine("[t:window,n:window_background] { rect = 531,0,802,552; }");
        sb.AppendLine("[t:button,n:button_close] { rect = 759,10,791,42; texture = b_gui_ig_m_closebtn-up; }");
        sb.AppendLine("[t:button,n:button_page_left] { rect = 562,99,594,131; texture = b_gui_ig_m_shop_page-lt-up; }");
        sb.AppendLine("[t:button,n:button_page_right] { rect = 736,99,768,131; texture = b_gui_ig_m_shop_page-rt-up; }");
        sb.AppendLine("[t:button,n:button_sell_all] { rect = 537,103,562,127; texture = b_gui_ig_m_shop_sellall-up; }");
        sb.AppendLine("[t:gridbox,n:gridbox_store] { rect = 536,131,792,547; columns = 8; rows = 13; }");
        sb.AppendLine("[t:text,n:text_selected_tab] { rect = 560,88,770,106; }");
        sb.AppendLine("[t:text,n:text_page_numbers] { rect = 597,106,733,124; }");
        sb.AppendLine("[t:text_box,n:text_store_name] { rect = 582,5,749,44; }");
        sb.AppendLine("[t:window,n:window_portrait_default] { rect = 537,3,601,67; texture = b_gui_ig_i_ic_c_default-store; }");
        for (int i = 1; i <= 8; i++)
        {
            int x = 534 + (i - 1) * 33;
            sb.AppendLine($"[t:tab,n:tab_item_{i}] {{ rect = {x},56,{x + 32},88; " +
                "texture = b_gui_ig_m_shop_tab-down; [messages] { " +
                "oncheck = loadtexture(b_gui_ig_m_shop_tab-up); } }");
        }
        var labels = new[]
        {
            ("text_melee", "Melee Weapons"), ("text_ranged", "Ranged Weapons"),
            ("text_armor", "Armor"), ("text_shield", "Shields"),
            ("text_cmagic", "Combat Magic"), ("text_nmagic", "Nature Magic"),
            ("text_potion", "Potions"), ("text_misc", "Miscellaneous"),
        };
        foreach (var (name, text) in labels)
            sb.AppendLine($"[t:text,n:{name}] {{ rect = 4,0,4,0; text = \"{text}\"; visible = false; }}");
        sb.AppendLine("}");
        return sb.ToString();
    }

    internal static Ds2PanelDocument Doc() =>
        Ds2PanelLibrary.FromSources(new[] { StoreGas() })
            .LoadText(StoreGas(), "store.gas");

    internal static Ds2StoreScreen Screen()
    {
        var doc = Doc();
        return new Ds2StoreScreen(path => path == Ds2StoreScreen.StorePath ? doc : null);
    }

    internal static Ds2PanelRenderer Renderer() => new(null!, null!);

    internal static (float X, float Y) Center(Ds2PanelDocument doc, string name)
    {
        var rect = Ds2PanelRenderer.Transform(doc, 800, 600)
            .Map(doc.Find(name)!.Rect);
        return ((rect.X0 + rect.X1) * 0.5f, (rect.Y0 + rect.Y1) * 0.5f);
    }

    internal static Ds2StoreResult Click(Ds2StoreScreen screen, string name)
    {
        var r = Renderer();
        var (x, y) = Center(screen.Document, name);
        screen.OnMouseMove(r, 800, 600, x, y);
        screen.OnMouseDown(r, 800, 600, x, y);
        return screen.OnMouseUp(r, 800, 600, x, y);
    }

    internal static VendorDefinition Vendor(int count = 0)
    {
        var stock = new List<VendorStockItem>
        {
            new() { ItemReference = "sword", ScreenName = "Sword", Price = 10, Slot = "weapons" },
            new() { ItemReference = "bow", ScreenName = "Bow", Price = 20, Slot = "ranged" },
            new() { ItemReference = "potion_small", ScreenName = "Potion", Price = 5, Slot = "misc" },
            new() { ItemReference = "armor1", ScreenName = "Armor", Price = 50, Slot = "armor" },
        };
        for (int i = 0; i < count; i++)
            stock.Add(new VendorStockItem { ItemReference = $"item{i}",
                ScreenName = $"Item {i}", Price = 1, Slot = "weapons" });
        return new VendorDefinition { ScreenName = "Merchant", Stock = stock };
    }

}
