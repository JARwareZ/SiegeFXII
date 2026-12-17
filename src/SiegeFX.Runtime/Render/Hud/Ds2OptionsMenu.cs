using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Authentic DS2 options menu: options.gas chrome/tabs/buttons, the four
/// options_video/audio/input/game sub-tab GAS documents, plus the bindings
/// and item-filters sub-screens. Edits the existing OptionsMenuPanel staged
/// settings and routes tab/OK/Cancel/Defaults through its own handlers.
/// </summary>
internal sealed partial class Ds2OptionsMenu
{
    enum SubScreen { None, Bindings, ItemFilters }
    readonly Ds2PanelDocument _main, _video, _audio, _input, _game, _bindings, _filters;
    readonly HashSet<string> _filtersOn = new(StringComparer.OrdinalIgnoreCase);
    SubScreen _sub = SubScreen.None;
    string? _dragSlider;
    int _bindScroll;
    bool _flipMouse;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public bool AudioChanged { get; private set; }
    public int MainWidgetCount => _main.Widgets.Count;
    public IEnumerable<Ds2PanelDocument> Documents =>
        new[] { _main, _video, _audio, _input, _game, _bindings, _filters };

    public Ds2OptionsMenu(Ds2PanelRenderer renderer)
    {
        _main = WithSize(renderer.Load("/ui/interfaces/backend/options/options.gas"), 800, 600);
        _video = WithSize(renderer.Load("/ui/interfaces/backend/options_video/options_video.gas"), 800, 600);
        _audio = WithSize(renderer.Load("/ui/interfaces/backend/options_audio/options_audio.gas"), 800, 600);
        _input = WithSize(renderer.Load("/ui/interfaces/backend/options_input/options_input.gas"), 800, 600);
        _game = WithSize(renderer.Load("/ui/interfaces/backend/options_game/options_game.gas"), 800, 600);
        _bindings = WithSize(renderer.Load("/ui/interfaces/backend/options_bindings/options_bindings.gas"), 800, 600);
        _filters = WithSize(renderer.Load("/ui/interfaces/backend/options_item_filters/options_item_filters.gas"), 800, 600);
        Console.WriteLine($"[ds2-ui] options.gas: {_main.Widgets.Count} widgets; tabs " +
                          $"video={_video.Widgets.Count} audio={_audio.Widgets.Count} " +
                          $"input={_input.Widgets.Count} game={_game.Widgets.Count} " +
                          $"bindings={_bindings.Widgets.Count} filters={_filters.Widgets.Count}");
    }

    static Ds2PanelDocument WithSize(Ds2PanelDocument? doc, float w, float h) => doc is null
        ? new Ds2PanelDocument { AuthoredWidth = w, AuthoredHeight = h }
        : new Ds2PanelDocument { Name = doc.Name, AuthoredWidth = w, AuthoredHeight = h,
            Centered = doc.Centered, Widgets = doc.Widgets };

    public void Reset()
    {
        HoverName = PressedName = null;
        _dragSlider = null;
        _sub = SubScreen.None;
        _bindScroll = 0;
        AudioChanged = false;
    }

    public bool ConsumeAudioChanged()
    {
        bool v = AudioChanged;
        AudioChanged = false;
        return v;
    }

    Ds2PanelDocument TabDoc(OptionsMenuPanel panel)
    {
        if (_sub == SubScreen.Bindings) return _bindings;
        if (_sub == SubScreen.ItemFilters) return _filters;
        return panel.ActiveTab switch
        {
            OptionsMenuPanel.Tab.Audio => _audio,
            OptionsMenuPanel.Tab.Input => _input,
            OptionsMenuPanel.Tab.Game => _game,
            OptionsMenuPanel.Tab.Advanced => _game,
            _ => _video,
        };
    }

    Ds2PanelWidget? Hit(Ds2PanelRenderer r, int vw, int vh, float px, float py, OptionsMenuPanel panel)
    {
        var sub = TabDoc(panel);
        var subFilter = _sub == SubScreen.None
            ? (Func<Ds2PanelWidget, bool>)IsTabInteractive
            : IsSubScreenInteractive;
        var subHit = r.Hit(sub, vw, vh, px, py, subFilter);
        if (_sub == SubScreen.Bindings || _sub == SubScreen.ItemFilters) return subHit;
        if (subHit is not null) return subHit;
        return r.Hit(_main, vw, vh, px, py, w => w.IsActionable
            && w.Name is "button_ok" or "button_cancel" or "tab_video" or "tab_audio"
                or "tab_input" or "tab_game");
    }

    public void OnMouseMove(Ds2PanelRenderer r, int vw, int vh, float px, float py, OptionsMenuPanel panel)
    {
        if (_dragSlider is not null)
        {
            UpdateSliderDrag(r, vw, vh, px, panel);
            return;
        }
        HoverName = Hit(r, vw, vh, px, py, panel)?.Name;
    }

    public void OnMouseDown(Ds2PanelRenderer r, int vw, int vh, float px, float py, OptionsMenuPanel panel)
    {
        var hit = Hit(r, vw, vh, px, py, panel);
        PressedName = hit?.Name;
        _dragSlider = null;
        if (hit is { Kind: Ds2PanelKind.Slider } && _sub == SubScreen.None)
        {
            _dragSlider = hit.Name;
            UpdateSliderDrag(r, vw, vh, px, panel);
        }
    }

    public void OnMouseUp(Ds2PanelRenderer r, int vw, int vh, float px, float py, OptionsMenuPanel panel)
    {
        var pressed = PressedName;
        PressedName = null;
        bool dragging = _dragSlider is not null;
        _dragSlider = null;
        if (dragging) return;
        var hit = Hit(r, vw, vh, px, py, panel);
        if (hit is null || !string.Equals(hit.Name, pressed, StringComparison.Ordinal)) return;
        ApplyClick(r, vw, vh, hit, panel, backward: false);
    }

    public void OnRightClick(Ds2PanelRenderer r, int vw, int vh, float px, float py, OptionsMenuPanel panel)
    {
        if (_dragSlider is not null) return;
        var hit = Hit(r, vw, vh, px, py, panel);
        if (hit is null) return;
        ApplyClick(r, vw, vh, hit, panel, backward: true);
    }

    public void OnScroll(float dy, OptionsMenuPanel panel)
    {
        if (_sub == SubScreen.Bindings)
        {
            int max = Math.Max(0, KeyBindingRegistry.Defs.Length - 10);
            _bindScroll = Math.Clamp(_bindScroll - (int)MathF.Sign(dy) * 2, 0, max);
        }
    }

    public bool HandleEscape(OptionsMenuPanel panel)
    {
        if (_sub == SubScreen.None) return false;
        if (_sub == SubScreen.Bindings) panel.CloseSubScreenHotkeys();
        _sub = SubScreen.None;
        HoverName = PressedName = null;
        return true;
    }
}
