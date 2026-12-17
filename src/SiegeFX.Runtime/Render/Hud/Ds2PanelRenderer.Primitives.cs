using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2PanelRenderer
{
    public void DrawTexture(IconRenderer icons, int vw, int vh, string? texName,
        Ds2UiRect r, Vector4 tint, Ds2UiRect? gasUv = null, bool tiled = false,
        float rotation = 0f)
    {
        var tex = Tex(texName);
        if (tex is null) return;
        int x = (int)MathF.Round(r.X0), y = (int)MathF.Round(r.Y0);
        int w = (int)MathF.Round(r.Width), h = (int)MathF.Round(r.Height);
        if (w <= 0 || h <= 0) return;
        var uv = gasUv ?? Ds2UiUv.Full;
        if (MathF.Abs(rotation) > 1e-4f)
        {
            var vuv = Ds2UiUv.ToVisualTopDown(uv);
            icons.DrawIconRotated(vw, vh, tex, x, y, w, h, rotation, tint,
                vuv.X0, vuv.Y0, vuv.X1, vuv.Y1);
            return;
        }
        if (tiled)
        {
            DrawTiled(icons, vw, vh, tex, x, y, w, h, tint, uv);
            return;
        }
        var vuv2 = Ds2UiUv.ToVisualTopDown(uv);
        icons.DrawIcon(vw, vh, tex, x, y, w, h, tint,
            vuv2.X0, vuv2.Y0, vuv2.X1, vuv2.Y1);
    }

    void DrawTiled(IconRenderer icons, int vw, int vh, GlTexture tex,
        int x, int y, int w, int h, Vector4 tint, Ds2UiRect gasUv)
    {
        float spanU = gasUv.X1 - gasUv.X0, spanV = gasUv.Y1 - gasUv.Y0;
        if (spanU <= 1e-4f || spanV <= 1e-4f) return;
        for (int ku = (int)MathF.Floor(gasUv.X0); ku < gasUv.X1; ku++)
        {
            float u0 = MathF.Max(gasUv.X0, ku), u1 = MathF.Min(gasUv.X1, ku + 1);
            if (u1 <= u0) continue;
            float fx0 = (u0 - gasUv.X0) / spanU, fx1 = (u1 - gasUv.X0) / spanU;
            int sx = x + (int)MathF.Round(w * fx0);
            int sw = Math.Max(1, (int)MathF.Round(w * fx1) - (int)MathF.Round(w * fx0));
            for (int kv = (int)MathF.Floor(gasUv.Y0); kv < gasUv.Y1; kv++)
            {
                float v0 = MathF.Max(gasUv.Y0, kv), v1 = MathF.Min(gasUv.Y1, kv + 1);
                if (v1 <= v0) continue;
                float fy0 = (v0 - gasUv.Y0) / spanV, fy1 = (v1 - gasUv.Y0) / spanV;
                int sy = y + (int)MathF.Round(h * fy0);
                int sh = Math.Max(1, (int)MathF.Round(h * fy1) - (int)MathF.Round(h * fy0));
                var sub = Ds2UiUv.ToVisualTopDown(new Ds2UiRect(
                    u0 - ku, v0 - kv, u1 - ku, v1 - kv));
                icons.DrawIcon(vw, vh, tex, sx, sy, sw, sh, tint,
                    sub.X0, sub.Y0, sub.X1, sub.Y1);
            }
        }
    }

    public bool DrawGrid(IconRenderer icons, int vw, int vh, string? gridName,
        int x, int y, int w, int h, Vector4 tint, float scale)
    {
        var grid = _library.Grid(gridName);
        if (grid is null || grid.Tiles.Count == 0 || w <= 0 || h <= 0) return false;
        if (grid.Tiles.Count == 1)
        {
            DrawTexture(icons, vw, vh, grid.Tiles[0].Texture,
                new Ds2UiRect(x, y, x + w, y + h), tint, grid.Tiles[0].Uv);
            return true;
        }
        if (grid.GridType.StartsWith("three_by_one", StringComparison.OrdinalIgnoreCase)
            && grid.Tiles.Count >= 3)
        {
            int cw = Math.Min(w / 2, Math.Max(1, (int)MathF.Round(TexWidth(grid.Tiles[0].Texture) * scale)));
            DrawTile(icons, vw, vh, grid.Tiles[0], x, y, cw, h, tint);
            DrawTile(icons, vw, vh, grid.Tiles[1], x + cw, y, Math.Max(0, w - cw * 2), h, tint);
            DrawTile(icons, vw, vh, grid.Tiles[2], x + w - cw, y, cw, h, tint);
            return true;
        }
        if (grid.GridType.StartsWith("three_by_three", StringComparison.OrdinalIgnoreCase)
            && grid.Tiles.Count >= 9)
        {
            int cw = Math.Min(w / 2, Math.Max(1, (int)MathF.Round(TexWidth(grid.Tiles[0].Texture) * scale)));
            int ch = Math.Min(h / 2, Math.Max(1, (int)MathF.Round(TexHeight(grid.Tiles[0].Texture) * scale)));
            int mx = cw, mw = Math.Max(0, w - cw * 2);
            int my = ch, mh = Math.Max(0, h - ch * 2);
            // top row, middle row, bottom row
            int[] xs = { x, x + mx, x + w - cw };
            int[] ws = { cw, mw, cw };
            int[] ys = { y, y + my, y + h - ch };
            int[] hs = { ch, mh, ch };
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    DrawTile(icons, vw, vh, grid.Tiles[row * 3 + col],
                        xs[col], ys[row], ws[col], hs[row], tint);
            return true;
        }
        return false;
    }

    void DrawTile(IconRenderer icons, int vw, int vh, Ds2GridTile tile,
        int x, int y, int w, int h, Vector4 tint)
    {
        if (w <= 0 || h <= 0) return;
        DrawTexture(icons, vw, vh, tile.Texture,
            new Ds2UiRect(x, y, x + w, y + h), tint, tile.Uv);
    }

    int TexWidth(string name) => Tex(name)?.Width ?? 16;
    int TexHeight(string name) => Tex(name)?.Height ?? 16;
}
