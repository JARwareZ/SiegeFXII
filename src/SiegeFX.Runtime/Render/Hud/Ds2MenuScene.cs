using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Authentic DS2 main-menu scene driven by real main_menu.gas widgets and
/// DS2 texture/font assets. Owns its resolved GL textures and delegates input
/// state to <see cref="Ds2MenuController"/>; the host supplies the shared 2D
/// HUD renderers so no duplicate draw stack is built.
/// </summary>
internal sealed partial class Ds2MenuScene : IDisposable
{
    const string DefaultFont = "b_gui_fnt_16p_ringbearer-gold";
    const string InfoFont = "b_gui_fnt_16p_ringbearer-gold";
    const string BackdropTexture = "b_gui_fe_mn_back02";
    static readonly Vector4 White = new(1f, 1f, 1f, 1f);

    readonly GL _gl;
    readonly AssetResolver _resolver;
    readonly Ds2UiDocument _doc;
    readonly Ds2Menu3DScene? _scene3d;
    readonly Ds2MenuController _controller;
    readonly Dictionary<string, GlTexture?> _textures = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> _fontsRegistered = new(StringComparer.OrdinalIgnoreCase);
    readonly Ds2UiRect _infoBar;
    readonly Ds2PanelRenderer? _panelRenderer;
    readonly Ds2OptionsMenu? _ds2Options;
    readonly Ds2FrontendFlow? _frontend;
    readonly OptionsMenuPanel? _optionsPanel;
    readonly Action? _openOptions;
    readonly Action? _applyStagedAudio;

    public Ds2MenuController Controller => _controller;
    public Ds2FrontendFlow? Frontend => _frontend;
    public int WidgetCount => _doc.Widgets.Count;
    public bool Scene3DActive => _scene3d is not null;
    public string Scene3DSummary => _scene3d?.Summary ?? "fallback b_gui_fe_mn_back02";
    public int TextureCount => _textures.Count(kv => kv.Value is not null);
    public int FontCount => _fontsRegistered.Count;
    public GameDifficulty SelectedDifficulty => _frontend?.SelectedDifficulty ?? GameDifficulty.Normal;
    public string SelectedHeroTemplate => _frontend?.SelectedHeroTemplate ?? "hero_human_male";
    public string SelectedHeroName => _frontend?.HeroName ?? "";

    public Ds2MenuScene(GL gl, AssetResolver resolver, byte[] mainMenuGas,
        OptionsMenuPanel? optionsPanel = null, Func<string, byte[]?>? pathLoader = null,
        Action? openOptions = null, Action? applyStagedAudio = null)
    {
        _gl = gl;
        _resolver = resolver;
        _doc = Ds2UiDocument.Load(mainMenuGas);
        _controller = new Ds2MenuController(_doc);
        _infoBar = ComputeInfoBar(_doc);
        _optionsPanel = optionsPanel;
        _openOptions = openOptions;
        _applyStagedAudio = applyStagedAudio;
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { BackdropTexture };
        foreach (var w in _doc.Widgets)
            foreach (var n in new[] { w.Texture, w.HoverTexture, w.DownTexture, w.UpTexture, w.DisabledTexture })
                if (!string.IsNullOrWhiteSpace(n)) names.Add(n);
        foreach (var name in names) _textures[name] = LoadTexture(name);
        _scene3d = Ds2Menu3DScene.TryCreate(gl, resolver, pathLoader);
        if (pathLoader is null) return;
        try
        {
            _panelRenderer = new Ds2PanelRenderer(gl, resolver, pathLoader);
            _frontend = new Ds2FrontendFlow(_panelRenderer.Library, pathLoader);
            _ds2Options = new Ds2OptionsMenu(_panelRenderer);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"  [ds2-frontend] init failed: {ex.Message}");
            _panelRenderer?.Dispose();
            _panelRenderer = null;
            _frontend = null;
            _ds2Options = null;
        }
    }

    static Ds2UiRect ComputeInfoBar(Ds2UiDocument doc)
    {
        var info = doc.Widgets.Where(w => w.Kind == Ds2UiWidgetKind.Window
            && w.Name.StartsWith("window_info_", StringComparison.OrdinalIgnoreCase)).ToList();
        if (info.Count == 0) return new Ds2UiRect(216, 531, 588, 595);
        return new Ds2UiRect(info.Min(r => r.Rect.X0), info.Min(r => r.Rect.Y0),
            info.Max(r => r.Rect.X1), info.Max(r => r.Rect.Y1));
    }

    GlTexture? LoadTexture(string name)
    {
        try
        {
            if (!_resolver.TryLoadByBasename(name + ".dds", out var bytes)
                && !_resolver.TryLoadByBasename(name + ".raw", out bytes))
            {
                Console.Error.WriteLine($"  [ds2] menu: texture '{name}' missing");
                return null;
            }
            return new GlTexture(_gl, RawImage.Load(bytes));
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"  [ds2] menu: texture '{name}' failed: {ex.Message}");
            return null;
        }
    }

    public void PrepareText(TextRenderer text)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "b_gui_fnt_22p_ringbearer-gold",
            "b_gui_fnt_16p_ringbearer-gold",
            "b_gui_fnt_9p_ringbearer-gold",
        };
        foreach (var w in _doc.Widgets)
            if (!string.IsNullOrWhiteSpace(w.FontType)) names.Add(w.FontType!);
        BitmapFont? fallback = null;
        foreach (var name in names)
        {
            var font = BitmapFont.TryLoadByName(_resolver, name);
            if (font is null) continue;
            text.AddFontVariant(name, font);
            _fontsRegistered.Add(name);
            fallback ??= font;
        }
        fallback ??= BitmapFont.TryLoadHud(_resolver, "12p");
        if (fallback is not null)
        {
            foreach (var name in names)
                if (!_fontsRegistered.Contains(name)) { text.AddFontVariant(name, fallback); _fontsRegistered.Add(name); }
            if (!text.HasFont) text.SetFont(fallback);
        }
        if (_panelRenderer is null) return;
        var docs = new List<Ds2PanelDocument>();
        if (_frontend is not null) docs.AddRange(_frontend.Documents);
        if (_ds2Options is not null) docs.AddRange(_ds2Options.Documents);
        _panelRenderer.PrepareText(text, docs);
    }

    GlTexture? Tex(string? name) =>
        name is not null && _textures.TryGetValue(name, out var t) ? t : null;

    public void Dispose()
    {
        _scene3d?.Dispose();
        foreach (var t in _textures.Values) t?.Dispose();
        _textures.Clear();
        _panelRenderer?.Dispose();
    }
}
