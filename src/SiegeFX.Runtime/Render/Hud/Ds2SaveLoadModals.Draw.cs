using System.Numerics;
using SiegeFX.Core.Assets;
using SiegeFX.Core.Save;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2SaveLoadModals
{
    public void Draw(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text, int vw, int vh,
        bool load, SaveGameDialog saveDialog, LoadGameDialog loadDialog, string? hoverName, string? pressedName)
    {
        if (icons is null) return;
        var saves = Saves();
        string? selectedPath = load ? loadDialog.Selected?.Path : saveDialog.Selected?.Path;
        int selected = -1;
        for (int i = 0; i < saves.Count; i++)
            if (string.Equals(saves[i].Path, selectedPath, StringComparison.OrdinalIgnoreCase)) { selected = i; break; }
        bool hasSelection = selected >= 0;
        var xf = Ds2PanelRenderer.Transform(_loadsave, vw, vh);
        var (list, rowH, pad, visible) = ListMetrics(_loadsave, xf);
        EnsureSelectedVisible(load, selected, visible, saves.Count);
        int scroll = load ? LoadScroll : SaveScroll;
        string? desc = null;
        if (selected >= 0)
        {
            var slot = saves[selected];
            desc = $"{slot.DisplayName}\n{slot.SavedAt.ToLocalTime():MMM d, yyyy  h:mm tt}\n{ShortRegion(slot.RegionPath)}";
        }
        string caret = ((Environment.TickCount64 / 500) % 2 == 0) ? "|" : "";
        var state = new Ds2PanelState
        {
            HoverName = hoverName,
            PressedName = pressedName,
            Visible = w => w.Visible && (!load || !w.HasGroup("save_group")
                && !w.Name.StartsWith("loadsave_game_name_edit", StringComparison.Ordinal)),
            Disabled = w => w.Name == "button_save_delete" && !hasSelection,
            Text = w => w.Name switch
            {
                "loadsave_game_title" => load ? "Load Game" : null,
                "save_text_ok" => load ? "Load" : null,
                "loadsave_game_name_edit_box" => load ? null : saveDialog.NameText + caret,
                "loadsave_game_name_text" => desc,
                _ => null,
            },
        };
        r.DrawDocument(icons, text, null, _loadsave, vw, vh, state);
        if (text is null) return;
        int ts = Math.Max(1, (int)MathF.Round(xf.Scale));
        int lineH = Math.Max(1, text.LineHeightOf(RowFont)) * ts;
        int padX = Math.Max(2, (int)MathF.Round(6f * xf.Scale));
        for (int i = 0; i < visible; i++)
        {
            int idx = scroll + i;
            if (idx >= saves.Count) break;
            int ry = (int)MathF.Round(list.Y0) + pad + i * rowH;
            if (idx == selected)
                r.DrawGrid(icons, vw, vh, "ui_c_selection",
                    (int)MathF.Round(list.X0) + 2, ry,
                    Math.Max(1, (int)MathF.Round(list.Width) - 4), rowH,
                    new Vector4(1f, 1f, 1f, 0.6f), xf.Scale);
            var slot = saves[idx];
            string row = $"{slot.DisplayName} ({slot.SavedAt.ToLocalTime():M/d h:mmtt})";
            int maxW = Math.Max(1, (int)MathF.Round(list.Width) - padX * 2);
            row = Truncate(text, row, maxW / ts, RowFont);
            text.DrawString(RowFont, vw, vh, row, (int)MathF.Round(list.X0) + padX,
                ry + Math.Max(0, (rowH - lineH) / 2), Vector4.One, ts);
        }
    }

    public void DrawQuickSave(Ds2PanelRenderer r, IconRenderer? icons, TextRenderer? text,
        int vw, int vh, float alpha)
    {
        if (icons is null) return;
        var state = new Ds2PanelState
        {
            Visible = _ => alpha > 0f,
            Texture = w => w.Name == "saveload_bar" ? "b_gui_el_progressbar-mid" : null,
        };
        r.DrawDocument(icons, text, null, _quickSave, vw, vh, state);
    }

    static string ShortRegion(string path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        int i = path.LastIndexOf('/');
        return i >= 0 && i + 1 < path.Length ? path[(i + 1)..] : path;
    }

    static string Truncate(TextRenderer text, string s, int maxPx, string font)
    {
        if (text.MeasureWidth(font, s) <= maxPx) return s;
        while (s.Length > 1 && text.MeasureWidth(font, s + "...") > maxPx) s = s[..^1];
        return s + "...";
    }
}
