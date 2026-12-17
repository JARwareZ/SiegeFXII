using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>DS2 5x13 inventory grid drawn over character_inventory.gas's
/// b_gui_ig_m2_invback-01..04 background windows. Placement/drag logic is the
/// DS2-grid mirror of the host's InventoryPanel contract; host keeps ownership
/// of drops, equips, loot rules and capacity checks.</summary>
internal sealed partial class Ds2InventoryPanel
{
    readonly Ds2PanelDocument _bg;
    public Ds2InventoryGrid Grid { get; }
    public Ds2InventoryGridSpec Spec => Grid.Spec;

    public Ds2InventoryPanel(Ds2PanelDocument inventoryDoc, Ds2InventoryGridSpec spec)
    {
        _bg = inventoryDoc;
        Ds2UiRect? bounds = null;
        foreach (var w in inventoryDoc.Widgets)
        {
            if (!w.Name.StartsWith("window_inv_bg_", StringComparison.OrdinalIgnoreCase)) continue;
            bounds = bounds is null ? w.Rect : Union(bounds.Value, w.Rect);
        }
        Grid = new Ds2InventoryGrid(spec, bounds ?? spec.Rect);
    }

    static Ds2UiRect Union(Ds2UiRect a, Ds2UiRect b) =>
        new(MathF.Min(a.X0, b.X0), MathF.Min(a.Y0, b.Y0),
            MathF.Max(a.X1, b.X1), MathF.Max(a.Y1, b.Y1));

    public int BackgroundWidgetCount => _bg.Widgets.Count;
    public int PlacementCount => Grid.PlacementCount;
    public bool IsDragging => Grid.IsDragging;

    public void NotifyItemAdded() => Grid.NotifyItemAdded();
    public void NotifyItemRemoved(int index) => Grid.NotifyItemRemoved(index);
    public void Reset() => Grid.Reset();
    public void Arrange(IReadOnlyList<LootEntry> items,
        Func<string, (int W, int H)>? resolveGridSize) => Grid.Arrange(items, resolveGridSize);
    public bool IsPointInPanel(int vw, int vh, float px, float py) =>
        Grid.IsPointInPanel(vw, vh, px, py);
    public int TryHitTestItem(int vw, int vh, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize) =>
        Grid.TryHitTestItem(vw, vh, x, y, items, resolveGridSize);
    public bool OnMouseDown(int vw, int vh, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize) =>
        Grid.OnMouseDown(vw, vh, x, y, items, resolveGridSize);
    public void OnMouseMove(int x, int y) => Grid.OnMouseMove(x, y);
    public Ds2InventoryAction OnMouseUp(int vw, int vh, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize) =>
        Grid.OnMouseUp(vw, vh, x, y, items, resolveGridSize);
    public (int W, int H) FootprintOf(string reference,
        Func<string, (int W, int H)>? resolveGridSize) =>
        Grid.FootprintOf(reference, resolveGridSize);

    public Ds2UiRect GridScreenRect(int vw, int vh) =>
        Ds2UiTransform.Fit(vw, vh).Map(Spec.Rect);

    public void DrawChrome(Ds2PanelRenderer r, IconRenderer? icons, int vw, int vh)
    {
        if (icons is null) return;
        var xf = Ds2UiTransform.Fit(vw, vh);
        foreach (var w in _bg.Widgets)
        {
            if (!w.Visible || string.IsNullOrEmpty(w.Texture)) continue;
            Ds2CharacterDraw.DrawWidgetTexture(r, icons, vw, vh, w, xf,
                new Vector4(1f, 1f, 1f, w.Alpha));
        }
    }
}
