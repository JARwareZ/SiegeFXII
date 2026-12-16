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
    readonly Ds2MenuController _controller;
    readonly Dictionary<string, GlTexture?> _textures = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> _fontsRegistered = new(StringComparer.OrdinalIgnoreCase);
    readonly Ds2UiRect _infoBar;

    public Ds2MenuController Controller => _controller;
    public int WidgetCount => _doc.Widgets.Count;
    public int TextureCount => _textures.Count(kv => kv.Value is not null);
    public int FontCount => _fontsRegistered.Count;

    public Ds2MenuScene(GL gl, AssetResolver resolver, byte[] mainMenuGas)
    {
        _gl = gl;
        _resolver = resolver;
        _doc = Ds2UiDocument.Load(mainMenuGas);
        _controller = new Ds2MenuController(_doc);
        _infoBar = ComputeInfoBar(_doc);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { BackdropTexture };
        foreach (var w in _doc.Widgets)
            foreach (var n in new[] { w.Texture, w.HoverTexture, w.DownTexture, w.UpTexture, w.DisabledTexture })
                if (!string.IsNullOrWhiteSpace(n)) names.Add(n);
        foreach (var name in names) _textures[name] = LoadTexture(name);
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
        if (fallback is null) return;
        foreach (var name in names)
            if (!_fontsRegistered.Contains(name)) { text.AddFontVariant(name, fallback); _fontsRegistered.Add(name); }
        if (!text.HasFont) text.SetFont(fallback);
    }

    GlTexture? Tex(string? name) =>
        name is not null && _textures.TryGetValue(name, out var t) ? t : null;

    public void Dispose()
    {
        foreach (var t in _textures.Values) t?.Dispose();
        _textures.Clear();
    }
}
