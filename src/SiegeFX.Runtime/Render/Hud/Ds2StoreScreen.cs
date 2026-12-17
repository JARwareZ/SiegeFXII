using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2StoreAction { None, Buy, SellAll, Close }

internal enum Ds2StoreKey { Escape, Left, Right, PageUp, PageDown }

internal readonly record struct Ds2StoreResult(Ds2StoreAction Action, int StockIndex = -1)
{
    public static readonly Ds2StoreResult None = new(Ds2StoreAction.None);
    public bool IsNone => Action == Ds2StoreAction.None;

    public VendorAction ToVendorAction() => Action == Ds2StoreAction.Buy
        ? new VendorAction(VendorActionKind.Buy, StockIndex)
        : VendorAction.None();
}

internal readonly record struct Ds2StoreCell(int StockIndex, Ds2UiRect Rect);

/// <summary>
/// Authentic DS2 store/vendor screen from store.gas: shopback plates, 8 tab
/// strips with icons, page controls, sell-all, close, store portrait/name,
/// selected-tab and page text, and the 8x13 gridbox shelf. All economy rules
/// stay in the host; item footprints/potionness reuse VendorPanel hooks and
/// actions reuse the existing <see cref="VendorAction"/> contract.
/// </summary>
internal sealed partial class Ds2StoreScreen
{
    internal const string StorePath = "/ui/interfaces/backend/store/store.gas";
    internal const int TabCount = 8;
    static readonly string[] TabTextWidgets =
    {
        "text_melee", "text_ranged", "text_armor", "text_shield",
        "text_cmagic", "text_nmagic", "text_potion", "text_misc",
    };

    readonly Ds2PanelDocument _doc;
    readonly List<Ds2StoreCell> _placed = new();
    VendorDefinition? _vendor;
    int _pageCount = 1;

    public bool IsOpen => _vendor is not null;
    public VendorDefinition? OpenVendor => _vendor;
    public int SelectedTab { get; private set; }
    public int Page { get; private set; }
    public int PageCount => _pageCount;
    public int HoverStockIndex => _hoverStock;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public IReadOnlyList<Ds2StoreCell> Cells => _placed;
    public Func<VendorStockItem, int>? TabResolver { get; set; }
    public string? PortraitTexture { get; set; }
    public bool SellAllEnabled { get; set; } = true;
    public Ds2PanelDocument Document => _doc;
    public IEnumerable<Ds2PanelDocument> Documents { get { yield return _doc; } }

    public Ds2StoreScreen(Ds2PanelRenderer renderer) : this(renderer.Load) { }

    internal Ds2StoreScreen(Func<string, Ds2PanelDocument?> load)
    {
        _doc = load(StorePath)
            ?? new Ds2PanelDocument { Name = "store.gas", AuthoredWidth = 800, AuthoredHeight = 600 };
    }

    public void Open(VendorDefinition vendor)
    {
        _vendor = vendor;
        SelectedTab = FirstStockedTab();
        Page = 0;
        _pageCount = 1;
        _placed.Clear();
        HoverName = PressedName = null;
        _hoverStock = _pressStock = -1;
    }

    public void Close()
    {
        _vendor = null;
        Page = 0;
        _pageCount = 1;
        _placed.Clear();
        HoverName = PressedName = null;
        _hoverStock = _pressStock = -1;
    }

    int FirstStockedTab()
    {
        for (int t = 0; t < TabCount; t++)
            if (StockForTab(t).Any()) return t;
        return 0;
    }

    int TabFor(VendorStockItem item) => TabResolver is not null
        ? Math.Clamp(TabResolver(item), 0, TabCount - 1)
        : DefaultTabFor(item);

    internal static int DefaultTabFor(VendorStockItem item)
    {
        string slot = (item.Slot ?? "").Trim().ToLowerInvariant();
        bool potion = VendorPanel.IsPotion?.Invoke(item.ItemReference) ?? false;
        if (slot is "melee" or "melee_weapons" or "weapons") return 0;
        if (slot is "ranged" or "ranged_weapons") return 1;
        if (slot is "armor") return 2;
        if (slot is "shield" or "shields") return 3;
        if (slot is "cmagic" or "combat_magic" or "combat magic" or "magic") return 4;
        if (slot is "nmagic" or "nature_magic" or "nature magic") return 5;
        if (slot is "potion" or "potions") return 6;
        return potion ? 6 : 7;
    }

    IEnumerable<(int Index, VendorStockItem Item)> StockForTab(int tab)
    {
        if (_vendor is null) yield break;
        for (int i = 0; i < _vendor.Stock.Count; i++)
        {
            var item = _vendor.Stock[i];
            if (TabFor(item) == tab) yield return (i, item);
        }
    }

    public string TabLabel(int tab)
    {
        int i = Math.Clamp(tab, 0, TabCount - 1);
        return _doc.Find(TabTextWidgets[i])?.Text ?? "";
    }
}
