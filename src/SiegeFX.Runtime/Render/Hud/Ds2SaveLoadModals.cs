using System.Numerics;
using SiegeFX.Core.Assets;
using SiegeFX.Core.Save;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Authentic DS2 save/load dialogs from loadsave_game.gas plus the quick-save
/// progress bar from quick_save.gas. Slot rows reuse the existing dialog's
/// selected/name state; buttons map to the existing Save/Load dialog results.
/// </summary>
internal sealed partial class Ds2SaveLoadModals
{
    const string RowFont = "b_gui_fnt_12p_ringbearer-gold";
    readonly Ds2PanelDocument _loadsave;
    readonly Ds2PanelDocument _quickSave;
    readonly Ds2PanelDocument? _frontendLoad;
    DateTime _savesAt;
    IReadOnlyList<SaveStore.SaveSlot> _savesCache = Array.Empty<SaveStore.SaveSlot>();

    public int SaveScroll { get; private set; }
    public int LoadScroll { get; private set; }
    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _loadsave; yield return _quickSave;
            if (_frontendLoad is not null) yield return _frontendLoad;
        }
    }

    public Ds2SaveLoadModals(Ds2PanelRenderer renderer)
    {
        _loadsave = WithSize(renderer.Load("/ui/interfaces/backend/loadsave_game/loadsave_game.gas"), 640, 480);
        _quickSave = WithSize(renderer.Load("/ui/interfaces/backend/quick_save/quick_save.gas"), 640, 480);
        _frontendLoad = renderer.Load("/ui/interfaces/frontend/load_game/load_game.gas");
        Console.WriteLine($"[ds2-ui] loadsave_game.gas: {_loadsave.Widgets.Count} widgets; " +
                          $"quick_save.gas: {_quickSave.Widgets.Count} widgets; " +
                          $"frontend load_game.gas: {_frontendLoad?.Widgets.Count ?? 0} widgets");
    }

    static Ds2PanelDocument WithSize(Ds2PanelDocument? doc, float w, float h) => doc is null
        ? new Ds2PanelDocument { AuthoredWidth = w, AuthoredHeight = h }
        : new Ds2PanelDocument { Name = doc.Name, AuthoredWidth = w, AuthoredHeight = h,
            Centered = doc.Centered, Widgets = doc.Widgets };

    public void ResetScroll() { SaveScroll = 0; LoadScroll = 0; }

    IReadOnlyList<SaveStore.SaveSlot> Saves()
    {
        var now = DateTime.UtcNow;
        if ((now - _savesAt).TotalMilliseconds > 400)
        {
            _savesAt = now;
            try { _savesCache = SaveStore.ListSaves(); }
            catch { _savesCache = Array.Empty<SaveStore.SaveSlot>(); }
        }
        return _savesCache;
    }

    static (Ds2UiRect List, int RowH, int Pad, int Visible) ListMetrics(
        Ds2PanelDocument doc, Ds2UiTransform xf)
    {
        var listW = doc.Find("loadsave_game_listbox");
        var rect = xf.Map(listW?.Rect ?? new Ds2UiRect(252, 266, 544, 406));
        int rowH = Math.Max(1, (int)MathF.Round(16f * xf.Scale));
        int pad = Math.Max(1, (int)MathF.Round(2f * xf.Scale));
        int visible = Math.Max(1, ((int)MathF.Round(rect.Height) - pad * 2) / rowH);
        return (rect, rowH, pad, visible);
    }

    public void Scroll(Ds2PanelRenderer r, int vw, int vh, bool load, int dir, int count)
    {
        var xf = Ds2PanelRenderer.Transform(_loadsave, vw, vh);
        var (_, _, _, visible) = ListMetrics(_loadsave, xf);
        int max = Math.Max(0, count - visible);
        if (load) LoadScroll = Math.Clamp(LoadScroll - dir, 0, max);
        else SaveScroll = Math.Clamp(SaveScroll - dir, 0, max);
    }

    public Ds2PanelWidget? HitButton(Ds2PanelRenderer r, int vw, int vh, float px, float py,
        bool hasSelection)
    {
        Func<Ds2PanelWidget, bool> filter = w =>
            w.Name is "button_save_okay" or "button_save_delete" or "button_save_cancel"
            && !(w.Name == "button_save_delete" && !hasSelection);
        return r.Hit(_loadsave, vw, vh, px, py, filter);
    }

    public int HitRow(int vw, int vh, float px, float py, bool load, int count)
    {
        if (_loadsave.Widgets.Count == 0) return -1;
        var xf = Ds2PanelRenderer.Transform(_loadsave, vw, vh);
        var (list, rowH, pad, visible) = ListMetrics(_loadsave, xf);
        int scroll = load ? LoadScroll : SaveScroll;
        if (!list.Contains(px, py)) return -1;
        int rel = (int)(py - (list.Y0 + pad));
        if (rel < 0) return -1;
        int row = rel / rowH;
        if (row < 0 || row >= visible) return -1;
        int index = row + scroll;
        return index >= 0 && index < count ? index : -1;
    }

    void EnsureSelectedVisible(bool load, int selected, int visible, int count)
    {
        int max = Math.Max(0, count - visible);
        if (load)
        {
            if (selected >= 0 && (selected < LoadScroll || selected >= LoadScroll + visible))
                LoadScroll = Math.Clamp(selected - visible + 1, 0, max);
            LoadScroll = Math.Clamp(LoadScroll, 0, max);
        }
        else
        {
            if (selected >= 0 && (selected < SaveScroll || selected >= SaveScroll + visible))
                SaveScroll = Math.Clamp(selected - visible + 1, 0, max);
            SaveScroll = Math.Clamp(SaveScroll, 0, max);
        }
    }
}
