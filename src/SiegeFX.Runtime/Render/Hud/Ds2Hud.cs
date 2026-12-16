using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;
namespace SiegeFX.Runtime.Render.Hud;
/// <summary>
/// DS2 in-game HUD driven by the shipped DS2 interface GAS documents
/// (data_bar.gas, character_awp.gas) and their DDS textures. Owns hit
/// state for the data-bar/AWP hotspots and the resolved GL textures.
/// </summary>
internal sealed partial class Ds2Hud : IDisposable
{
    readonly GL _gl;
    readonly AssetResolver _resolver;
    readonly Ds2UiDocument _dataBar;
    readonly Ds2UiDocument _awp;
    readonly Dictionary<string, GlTexture?> _textures = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Ds2UiWidget> _dataBarByName = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Ds2UiWidget> _awpByName = new(StringComparer.OrdinalIgnoreCase);
    readonly List<Ds2UiWidget> _dataBarActions;
    readonly List<Ds2UiWidget> _awpActions;
    public string? HoveredName { get; private set; }
    public string? PressedName { get; private set; }
    public bool RadarLarge { get; set; }
    public int DataBarWidgetCount => _dataBar.Widgets.Count;
    public int AwpWidgetCount => _awp.Widgets.Count;
    public int TextureCount => _textures.Count(kv => kv.Value is not null);
    public Ds2Hud(GL gl, AssetResolver resolver)
    {
        _gl = gl;
        _resolver = resolver;
        _dataBar = LoadDoc("data_bar.gas");
        _awp = LoadDoc("character_awp.gas");
        foreach (var w in _dataBar.Widgets) _dataBarByName[w.Name] = w;
        foreach (var w in _awp.Widgets) _awpByName[w.Name] = w;
        _dataBarActions = _dataBar.Widgets.Where(w => w.Visible && IsActionable(w)).ToList();
        _awpActions = _awp.Widgets.Where(w => w.Visible && IsActionable(w)
            && w.HasGroup("character_1")).ToList();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var w in _dataBar.Widgets.Concat(_awp.Widgets))
        {
            if (!w.Visible) continue;
            foreach (var n in WidgetTextures(w))
                if (!string.IsNullOrWhiteSpace(n)) names.Add(n);
        }
        foreach (var n in new[] { "b_gui_ig_m_radarblack", "b_gui_ig_m_rdr",
                     "b_gui_ig_m_radarblack-lrg", "b_gui_ig_m_rdr-lrg" }) names.Add(n);
        foreach (var n in names) Tex(n);
        Console.WriteLine($"[ds2-hud] loaded: data_bar={_dataBar.Widgets.Count} widgets " +
            $"({_dataBarActions.Count} actions), character_awp={_awp.Widgets.Count} widgets " +
            $"({_awpActions.Count} player actions), textures={TextureCount}/{names.Count} DS2");
    }
    Ds2UiDocument LoadDoc(string basename)
    {
        try
        {
            if (_resolver.TryLoadByBasename(basename, out var bytes))
                return Ds2UiDocument.Load(bytes);
            Console.Error.WriteLine($"[ds2-hud] {basename} missing from DS2 tanks");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ds2-hud] {basename} parse failed: {ex.Message}");
        }
        return Ds2UiDocument.Parse("[t:interface,n:empty] {}");
    }
    static bool IsActionable(Ds2UiWidget w) =>
        !string.IsNullOrEmpty(w.Action) || !string.IsNullOrEmpty(w.CheckAction)
        || !string.IsNullOrEmpty(w.UncheckAction);
    static IEnumerable<string?> WidgetTextures(Ds2UiWidget w)
    {
        yield return w.Texture;
        yield return w.HoverTexture;
        yield return w.DownTexture;
        yield return w.CheckedTexture;
        yield return w.CheckedHoverTexture;
        yield return w.CheckedDownTexture;
    }
    internal GlTexture? Tex(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (_textures.TryGetValue(name, out var cached)) return cached;
        GlTexture? tex = null;
        try
        {
            if (_resolver.TryLoadByBasename(name + ".dds", out var bytes)
                || _resolver.TryLoadByBasename(name + ".raw", out bytes))
                tex = new GlTexture(_gl, RawImage.Load(bytes));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ds2-hud] texture '{name}' failed: {ex.Message}");
        }
        _textures[name] = tex;
        return tex;
    }
    internal Ds2UiWidget? FindActionAncestor(Ds2UiDocument doc, Ds2UiWidget w)
    {
        var map = ReferenceEquals(doc, _awp) ? _awpByName : _dataBarByName;
        var cur = w;
        for (int i = 0; i < 12 && cur is not null; i++)
        {
            if (IsActionable(cur)) return cur;
            if (string.IsNullOrEmpty(cur.ParentName) || !map.TryGetValue(cur.ParentName, out cur))
                return null;
        }
        return null;
    }
    bool FindAction(int vw, int vh, int px, int py, out Ds2UiWidget? widget)
    {
        widget = null;
        if (vw <= 0 || vh <= 0) return false;
        var t = Ds2UiTransform.Fit(vw, vh);
        var (ax, ay) = t.Unmap(px, py);
        for (int i = _dataBarActions.Count - 1; i >= 0; i--)
            if (_dataBarActions[i].Rect.Contains(ax, ay)) { widget = _dataBarActions[i]; return true; }
        for (int i = _awpActions.Count - 1; i >= 0; i--)
            if (_awpActions[i].Rect.Contains(ax, ay)) { widget = _awpActions[i]; return true; }
        return false;
    }
    public void UpdateHover(int vw, int vh, int px, int py)
        => HoveredName = FindAction(vw, vh, px, py, out var w) ? w!.Name : null;

    public bool MouseDown(int vw, int vh, int px, int py)
    {
        if (!FindAction(vw, vh, px, py, out var w)) { PressedName = null; return false; }
        PressedName = w!.Name;
        return true;
    }

    public (string Name, string Action)? MouseUp(int vw, int vh, int px, int py)
    {
        var pressed = PressedName;
        PressedName = null;
        if (pressed is null || !FindAction(vw, vh, px, py, out var w)
            || !string.Equals(w!.Name, pressed, StringComparison.Ordinal)) return null;
        var action = w.Action ?? w.CheckAction ?? w.UncheckAction ?? "";
        return (w.Name, action);
    }

    public void Dispose()
    {
        foreach (var t in _textures.Values) t?.Dispose();
        _textures.Clear();
    }
}
