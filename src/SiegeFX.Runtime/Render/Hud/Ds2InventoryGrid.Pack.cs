using SiegeFX.Core.Actors;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2InventoryGrid
{
    public void Pack(IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        Span<bool> occupied = new bool[Spec.Columns * Spec.Rows];
        for (int i = 0; i < items.Count; i++)
        {
            var (row, col) = _placements[i];
            if (row < 0 || col < 0) continue;
            var (w, h) = ResolveGrid(items[i].Reference, resolveGridSize);
            if (col + w > Spec.Columns || row + h > Spec.Rows
                || !FootprintClear(occupied, row, col, w, h))
            {
                _placements[i] = (-1, -1);
                continue;
            }
            MarkOccupied(occupied, row, col, w, h);
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (_placements[i].Row >= 0) continue;
            var (w, h) = ResolveGrid(items[i].Reference, resolveGridSize);
            for (int r = 0; r <= Spec.Rows - h; r++)
            {
                bool placed = false;
                for (int c = 0; c <= Spec.Columns - w; c++)
                {
                    if (!FootprintClear(occupied, r, c, w, h)) continue;
                    MarkOccupied(occupied, r, c, w, h);
                    _placements[i] = (r, c);
                    placed = true;
                    break;
                }
                if (placed) break;
            }
        }
    }

    public void Arrange(IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        if (_placements.Count != items.Count) return;
        _dragIndex = -1;
        var order = new List<int>(items.Count);
        for (int i = 0; i < items.Count; i++) order.Add(i);
        order.Sort((x, y) =>
        {
            var (wx, hx) = ResolveGrid(items[x].Reference, resolveGridSize);
            var (wy, hy) = ResolveGrid(items[y].Reference, resolveGridSize);
            int byArea = (wy * hy).CompareTo(wx * hx);
            if (byArea != 0) return byArea;
            int byHeight = hy.CompareTo(hx);
            if (byHeight != 0) return byHeight;
            return x.CompareTo(y);
        });
        for (int i = 0; i < _placements.Count; i++) _placements[i] = (-1, -1);
        Span<bool> occupied = new bool[Spec.Columns * Spec.Rows];
        foreach (int i in order)
        {
            var (w, h) = ResolveGrid(items[i].Reference, resolveGridSize);
            for (int r = 0; r <= Spec.Rows - h; r++)
            {
                bool placed = false;
                for (int c = 0; c <= Spec.Columns - w; c++)
                {
                    if (!FootprintClear(occupied, r, c, w, h)) continue;
                    MarkOccupied(occupied, r, c, w, h);
                    _placements[i] = (r, c);
                    placed = true;
                    break;
                }
                if (placed) break;
            }
        }
    }

    bool FootprintFreeIgnoring(int ignoreIndex, int row, int col, int w, int h,
        IReadOnlyList<LootEntry> items, Func<string, (int W, int H)>? resolveGridSize)
    {
        for (int j = 0; j < items.Count; j++)
        {
            if (j == ignoreIndex) continue;
            var (jr, jc) = _placements[j];
            if (jr < 0 || jc < 0) continue;
            var (jw, jh) = ResolveGrid(items[j].Reference, resolveGridSize);
            if (col + w <= jc || jc + jw <= col) continue;
            if (row + h <= jr || jr + jh <= row) continue;
            return false;
        }
        return true;
    }

    public (int W, int H) FootprintOf(string reference,
        Func<string, (int W, int H)>? resolveGridSize) => ResolveGrid(reference, resolveGridSize);

    (int W, int H) ResolveGrid(string reference, Func<string, (int W, int H)>? resolveGridSize)
    {
        var (w, h) = resolveGridSize?.Invoke(reference) ?? (1, 1);
        if (w < 1) w = 1;
        if (h < 1) h = 1;
        if (w > Spec.Columns) w = Spec.Columns;
        if (h > Spec.Rows) h = Spec.Rows;
        return (w, h);
    }

    bool FootprintClear(ReadOnlySpan<bool> occupied, int row, int col, int w, int h)
    {
        for (int dr = 0; dr < h; dr++)
            for (int dc = 0; dc < w; dc++)
                if (occupied[(row + dr) * Spec.Columns + (col + dc)]) return false;
        return true;
    }

    void MarkOccupied(Span<bool> occupied, int row, int col, int w, int h)
    {
        for (int dr = 0; dr < h; dr++)
            for (int dc = 0; dc < w; dc++)
                occupied[(row + dr) * Spec.Columns + (col + dc)] = true;
    }

    public bool CanFitAll(IReadOnlyList<LootEntry> items,
        Func<string, (int W, int H)>? resolveGridSize)
    {
        Span<bool> occupied = new bool[Spec.Columns * Spec.Rows];
        foreach (var it in items)
        {
            var (w, h) = ResolveGrid(it.Reference, resolveGridSize);
            bool placed = false;
            for (int r = 0; r <= Spec.Rows - h && !placed; r++)
                for (int c = 0; c <= Spec.Columns - w && !placed; c++)
                {
                    if (!FootprintClear(occupied, r, c, w, h)) continue;
                    MarkOccupied(occupied, r, c, w, h);
                    placed = true;
                }
            if (!placed) return false;
        }
        return true;
    }
}
