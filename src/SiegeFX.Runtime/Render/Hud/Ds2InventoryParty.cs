using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2PartyInventoryHitKind { None, Close, Sort, Portrait, Grid }

internal readonly record struct Ds2PartyInventoryHit(
    Ds2PartyInventoryHitKind Kind, string Widget = "", string? Action = null);

internal readonly record struct Ds2PartyMemberLayout(
    bool Mini, int Member, string Group, Ds2UiRect Bounds, Ds2UiRect GridRect,
    Ds2UiRect PortraitRect, string? CloseWidget, string? SortWidget, string? NameWidget);

/// <summary>DS2 party inventory tiles from multi_inventories.gas (full-size
/// 5x13 bag) and mini_inventories.gas (compact 5x13 bag at 0.6 scale). Each
/// member group's GAS chrome/buttons/portrait/name is drawn from its group
/// widgets; member item grids reuse Ds2InventoryGrid state.</summary>
internal sealed partial class Ds2InventoryParty
{
    public const string MultiPath =
        "/ui/interfaces/backend/multi_inventories/multi_inventories.gas";
    public const string MiniPath =
        "/ui/interfaces/backend/mini_inventories/mini_inventories.gas";
    readonly Ds2PanelDocument _multi, _mini;
    readonly Dictionary<(bool Mini, int Member), Ds2InventoryGrid> _grids = new();

    public Ds2InventoryParty(Ds2PanelLibrary library, Func<string, string?> gasLoader)
    {
        _multi = LoadDoc(library, gasLoader(MultiPath), MultiPath);
        _mini = LoadDoc(library, gasLoader(MiniPath), MiniPath);
    }

    static Ds2PanelDocument LoadDoc(Ds2PanelLibrary library, string? gas, string path)
    {
        if (string.IsNullOrWhiteSpace(gas)) return new Ds2PanelDocument { Name = path };
        try { return library.LoadText(gas, path); }
        catch { return new Ds2PanelDocument { Name = path }; }
    }

    public int MultiWidgetCount => _multi.Widgets.Count;
    public int MiniWidgetCount => _mini.Widgets.Count;
    public int MultiMemberCount => CountMembers(_multi);
    public int MiniMemberCount => CountMembers(_mini);

    static int CountMembers(Ds2PanelDocument doc) =>
        doc.Widgets.Select(w => w.Name).Select(n =>
        {
            int i = n.LastIndexOf('_');
            return i > 0 && int.TryParse(n[(i + 1)..], out int m) ? m : 0;
        }).DefaultIfEmpty(0).Max();

    public Ds2PartyMemberLayout Layout(bool mini, int member)
    {
        var doc = mini ? _mini : _multi;
        int n = member + 1;
        string group = $"multi_{n}";
        var widgets = doc.Widgets.Where(w => w.HasGroup(group)).ToList();
        Ds2UiRect? bounds = null, grid = null, portrait = null;
        string? close = null, sort = null, name = null;
        foreach (var w in widgets)
        {
            if (w.Name == $"window_cover_{n}" || w.Name.StartsWith("window_inv_bg_", StringComparison.OrdinalIgnoreCase))
                bounds = bounds is null ? w.Rect : Union(bounds.Value, w.Rect);
            if (w.Name == $"window_grid_space_{n}") grid = w.Rect;
            if (w.Name.StartsWith("itemslot_portrait_", StringComparison.OrdinalIgnoreCase))
                portrait = w.Rect;
            if (w.Name == $"button_close_{n}") close = w.Name;
            if (w.Name == $"button_sort_{n}") sort = w.Name;
            if (w.Name == $"text_name_{n}") name = w.Name;
        }
        var gridRect = grid ?? new Ds2UiRect(194, 108, 354, 524);
        return new Ds2PartyMemberLayout(mini, member, group,
            bounds ?? gridRect, gridRect, portrait ?? default, close, sort, name);
    }

    static Ds2UiRect Union(Ds2UiRect a, Ds2UiRect b) =>
        new(MathF.Min(a.X0, b.X0), MathF.Min(a.Y0, b.Y0),
            MathF.Max(a.X1, b.X1), MathF.Max(a.Y1, b.Y1));

    public Ds2InventoryGridSpec GridSpec(bool mini, int member)
    {
        var layout = Layout(mini, member);
        var r = layout.GridRect;
        return new Ds2InventoryGridSpec
        {
            Columns = 5, Rows = 13,
            CellWidth = r.Width / 5f, CellHeight = r.Height / 13f, Rect = r,
        };
    }

    public Ds2InventoryGrid MemberGrid(bool mini, int member)
    {
        if (_grids.TryGetValue((mini, member), out var g)) return g;
        var layout = Layout(mini, member);
        g = new Ds2InventoryGrid(GridSpec(mini, member), layout.Bounds);
        _grids[(mini, member)] = g;
        return g;
    }

    public Ds2PartyInventoryHit Hit(bool mini, int member, int vw, int vh,
        float px, float py, IReadOnlyList<LootEntry>? items = null,
        Func<string, (int W, int H)>? gridSize = null)
    {
        var xf = Ds2UiTransform.Fit(vw, vh);
        var doc = mini ? _mini : _multi;
        string group = $"multi_{member + 1}";
        for (int i = doc.Widgets.Count - 1; i >= 0; i--)
        {
            var w = doc.Widgets[i];
            if (!w.HasGroup(group) || !xf.Map(w.Rect).Contains(px, py)) continue;
            if (w.Name.StartsWith("button_close_", StringComparison.OrdinalIgnoreCase))
                return new Ds2PartyInventoryHit(Ds2PartyInventoryHitKind.Close, w.Name, w.Action);
            if (w.Name.StartsWith("button_sort_", StringComparison.OrdinalIgnoreCase))
                return new Ds2PartyInventoryHit(Ds2PartyInventoryHitKind.Sort, w.Name, w.Action);
            if (w.Name.StartsWith("itemslot_portrait_", StringComparison.OrdinalIgnoreCase))
                return new Ds2PartyInventoryHit(Ds2PartyInventoryHitKind.Portrait, w.Name, w.Action);
        }
        var layout = Layout(mini, member);
        if (items is not null && xf.Map(layout.GridRect).Contains(px, py))
            return new Ds2PartyInventoryHit(Ds2PartyInventoryHitKind.Grid);
        return default;
    }
}
