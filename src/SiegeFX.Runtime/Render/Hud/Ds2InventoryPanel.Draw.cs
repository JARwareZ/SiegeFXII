using System.Numerics;
using SiegeFX.Core.Actors;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2InventoryPanel
{
    public void DrawItems(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, IReadOnlyList<LootEntry> items,
        Func<string, GlTexture?>? resolveIcon = null,
        Func<string, (int W, int H)>? resolveGridSize = null) =>
        DrawGridItems(r, icons, text, vw, vh, Grid, Spec, items, resolveIcon, resolveGridSize);

    public static void DrawGridItems(Ds2PanelRenderer r, IconRenderer? icons,
        TextRenderer? text, int vw, int vh, Ds2InventoryGrid grid,
        Ds2InventoryGridSpec spec, IReadOnlyList<LootEntry> items,
        Func<string, GlTexture?>? resolveIcon = null,
        Func<string, (int W, int H)>? resolveGridSize = null)
    {
        if (icons is null) return;
        grid.EnsurePlacements(items.Count);
        grid.Pack(items, resolveGridSize);
        var xf = Ds2UiTransform.Fit(vw, vh);
        var ink = new Vector4(1f, 1f, 1f, 1f);
        var ghost = new Vector4(1f, 1f, 1f, 0.65f);
        float cellW = spec.CellWidth * xf.Scale;
        float cellH = spec.CellHeight * xf.Scale;
        for (int i = 0; i < items.Count; i++)
        {
            if (i == grid.DragIndex) continue;
            var (row, col) = grid.PlacementAt(i);
            if (row < 0 || col < 0) continue;
            var (w, h) = grid.FootprintOf(items[i].Reference, resolveGridSize);
            var rect = xf.Map(new Ds2UiRect(
                spec.Rect.X0 + col * spec.CellWidth,
                spec.Rect.Y0 + row * spec.CellHeight,
                spec.Rect.X0 + (col + w) * spec.CellWidth,
                spec.Rect.Y0 + (row + h) * spec.CellHeight));
            DrawItemFace(icons, text, vw, vh, items[i].Reference, rect,
                resolveIcon, ink, xf.Scale);
        }
        if (grid.DragIndex >= 0 && grid.DragIndex < items.Count)
        {
            int dragIdx = grid.DragIndex;
            var (w, h) = grid.FootprintOf(items[dragIdx].Reference, resolveGridSize);
            var (ax, ay) = xf.Unmap(grid.MouseX, grid.MouseY);
            int targetCol = (int)MathF.Floor((ax - spec.Rect.X0) / spec.CellWidth);
            int targetRow = (int)MathF.Floor((ay - spec.Rect.Y0) / spec.CellHeight);
            bool snapped = targetCol >= 0 && targetRow >= 0
                && targetCol + w <= spec.Columns && targetRow + h <= spec.Rows;
            float gx, gy;
            if (snapped)
            {
                gx = xf.OffsetX + (spec.Rect.X0 + targetCol * spec.CellWidth) * xf.Scale;
                gy = xf.OffsetY + (spec.Rect.Y0 + targetRow * spec.CellHeight) * xf.Scale;
            }
            else
            {
                gx = grid.MouseX - w * cellW * 0.5f;
                gy = grid.MouseY - h * cellH * 0.5f;
            }
            var rect = new Ds2UiRect(gx, gy, gx + w * cellW, gy + h * cellH);
            DrawItemFace(icons, text, vw, vh, items[dragIdx].Reference, rect,
                resolveIcon, ghost, xf.Scale);
        }
    }

    static void DrawItemFace(IconRenderer icons, TextRenderer? text, int vw, int vh,
        string itemRef, Ds2UiRect rect, Func<string, GlTexture?>? resolveIcon,
        Vector4 tint, float scale)
    {
        var icon = resolveIcon?.Invoke(itemRef);
        if (icon is not null)
        {
            float inset = MathF.Max(1f, MathF.Round(scale));
            Ds2CharacterDraw.DrawIconInRect(icons, vw, vh, icon, rect, inset, tint);
            return;
        }
        if (text is null) return;
        string name = itemRef.StartsWith('_') ? itemRef[1..] : itemRef;
        if (name.Length > 6) name = name[..6];
        int ts = Math.Max(1, (int)MathF.Round(scale));
        var rc = new Ds2UiRect(rect.X0 + 2 * ts, rect.Y0 + 2 * ts, rect.X1, rect.Y1);
        text.DrawString(Ds2PanelRenderer.DefaultFont, vw, vh, name,
            (int)MathF.Round(rc.X0), (int)MathF.Round(rc.Y0), tint, ts);
    }
}
