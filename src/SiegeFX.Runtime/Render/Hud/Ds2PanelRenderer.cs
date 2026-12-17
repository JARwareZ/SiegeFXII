using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Renders authentic DS2 interface panels from resolved GAS widgets using DS2
/// DDS textures, grid images (three-by-one / three-by-three), DS2 fonts and
/// bottom-up GAS UVs converted once through <see cref="Ds2UiUv"/>.
/// </summary>
internal sealed partial class Ds2PanelRenderer : IDisposable
{
    internal const string DefaultFont = "b_gui_fnt_12p_ringbearer-gold";
    internal const string TitleFont = "b_gui_fnt_16p_ringbearer-gold";
    internal const string BigFont = "b_gui_fnt_22p_ringbearer-gold";

    readonly GL _gl;
    readonly AssetResolver _resolver;
    readonly Ds2PanelLibrary _library;
    readonly Dictionary<string, GlTexture?> _textures = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> _fontsRegistered = new(StringComparer.OrdinalIgnoreCase);

    public Ds2PanelLibrary Library => _library;
    public int TextureCount => _textures.Count(kv => kv.Value is not null);
    public int FontCount => _fontsRegistered.Count;

    public Ds2PanelRenderer(GL gl, AssetResolver resolver,
        Func<string, byte[]?>? pathLoader = null)
    {
        _gl = gl;
        _resolver = resolver;
        _library = new Ds2PanelLibrary(resolver, pathLoader).LoadCommonFromResolver();
    }

    public Ds2PanelDocument? Load(string name) => name.StartsWith('/')
        ? _library.LoadByPath(name) : _library.LoadByBasename(name);

    public GlTexture? Tex(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        name = name.Trim().Trim('"');
        if (name.Equals("none", StringComparison.OrdinalIgnoreCase)) return null;
        if (name.EndsWith(".dds", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".raw", StringComparison.OrdinalIgnoreCase))
            name = name[..^4];
        if (_textures.TryGetValue(name, out var cached)) return cached;
        GlTexture? tex = null;
        try
        {
            if (_resolver.TryLoadByBasename(name + ".dds", out var bytes)
                || _resolver.TryLoadByBasename(name + ".raw", out bytes))
                tex = new GlTexture(_gl, RawImage.Load(bytes));
            else
                Console.Error.WriteLine($"[ds2-ui] texture '{name}' missing");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ds2-ui] texture '{name}' failed: {ex.Message}");
        }
        _textures[name] = tex;
        return tex;
    }

    public void PrepareText(TextRenderer text, IEnumerable<Ds2PanelDocument> docs)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            DefaultFont, TitleFont, BigFont, "b_gui_fnt_16p_village-gold",
            "b_gui_fnt_12p_slyph-black",
        };
        foreach (var doc in docs)
            foreach (var w in doc.Widgets)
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
            if (!_fontsRegistered.Contains(name))
            {
                text.AddFontVariant(name, fallback);
                _fontsRegistered.Add(name);
            }
        if (!text.HasFont) text.SetFont(fallback);
    }


    public void Dispose()
    {
        foreach (var t in _textures.Values) t?.Dispose();
        _textures.Clear();
    }
}
