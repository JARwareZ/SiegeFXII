using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2InventoryActionKind { None, Moved, DropToWorld }
internal readonly record struct Ds2InventoryAction(Ds2InventoryActionKind Kind, int ItemIndex);

/// <summary>Placement/drag state for the DS2 5x13 inventory grid. Mirrors the
/// host's existing InventoryPanel interaction contract while using DS2's grid
/// geometry; item ownership, drop-to-world, equip and loot rules stay in the host.</summary>
internal sealed partial class Ds2InventoryGrid
{
    public bool IsPointInPanel(int viewportW, int viewportH, float px, float py)
    {
        var xf = Ds2UiTransform.Fit(viewportW, viewportH);
        return xf.Map(PanelBounds).Contains(px, py);
    }

    public void OnMouseMove(int x, int y) { _mouseX = x; _mouseY = y; }

    public int TryHitTestItem(int viewportW, int viewportH, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        EnsurePlacements(items.Count);
        Pack(items, resolveGridSize);
        var xf = Ds2UiTransform.Fit(viewportW, viewportH);
        var (ax, ay) = xf.Unmap(x, y);
        for (int i = 0; i < items.Count; i++)
        {
            var (row, col) = _placements[i];
            if (row < 0 || col < 0) continue;
            var (w, h) = ResolveGrid(items[i].Reference, resolveGridSize);
            float sx = Spec.Rect.X0 + col * Spec.CellWidth;
            float sy = Spec.Rect.Y0 + row * Spec.CellHeight;
            if (ax >= sx && ay >= sy && ax < sx + w * Spec.CellWidth
                && ay < sy + h * Spec.CellHeight) return i;
        }
        return -1;
    }

    public bool OnMouseDown(int viewportW, int viewportH, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        _mouseX = (int)MathF.Round(x); _mouseY = (int)MathF.Round(y);
        int idx = TryHitTestItem(viewportW, viewportH, x, y, items, resolveGridSize);
        if (idx < 0) return false;
        _dragIndex = idx;
        return true;
    }

    public Ds2InventoryAction OnMouseUp(int viewportW, int viewportH, float x, float y,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        if (_dragIndex < 0 || _dragIndex >= items.Count)
        {
            _dragIndex = -1;
            return new Ds2InventoryAction(Ds2InventoryActionKind.None, -1);
        }
        int i = _dragIndex;
        _dragIndex = -1;
        if (!IsPointInPanel(viewportW, viewportH, x, y))
            return new Ds2InventoryAction(Ds2InventoryActionKind.DropToWorld, i);
        var xf = Ds2UiTransform.Fit(viewportW, viewportH);
        var (ax, ay) = xf.Unmap(x, y);
        float gx = (ax - Spec.Rect.X0) / MathF.Max(1f, Spec.CellWidth);
        float gy = (ay - Spec.Rect.Y0) / MathF.Max(1f, Spec.CellHeight);
        int targetCol = (int)MathF.Floor(gx), targetRow = (int)MathF.Floor(gy);
        var (w, h) = ResolveGrid(items[i].Reference, resolveGridSize);
        if (targetCol < 0 || targetRow < 0
            || targetCol + w > Spec.Columns || targetRow + h > Spec.Rows)
            return new Ds2InventoryAction(Ds2InventoryActionKind.None, -1);
        if (!FootprintFreeIgnoring(i, targetRow, targetCol, w, h, items, resolveGridSize))
            return new Ds2InventoryAction(Ds2InventoryActionKind.None, -1);
        _placements[i] = (targetRow, targetCol);
        return new Ds2InventoryAction(Ds2InventoryActionKind.Moved, i);
    }
}
