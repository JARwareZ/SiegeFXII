using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Loads DS2 interface GAS panels together with the shipped common control
/// templates (/ui/interfaces/common/*.gas) and grid images
/// (/ui/config/grid_images/grid_images.gas), resolving common_template,
/// gi_background, state grids/textures and notify/call actions.
/// </summary>
internal sealed partial class Ds2PanelLibrary
{
    sealed class Template
    {
        public Dictionary<string, string> Attrs { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Messages { get; } = new(StringComparer.OrdinalIgnoreCase);
    }

    readonly Dictionary<string, Template> _templates = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Ds2GridImage> _grids = new(StringComparer.OrdinalIgnoreCase);
    readonly AssetResolver? _resolver;
    readonly Func<string, byte[]?>? _pathLoader;
    readonly Dictionary<string, Ds2PanelDocument?> _cache = new(StringComparer.OrdinalIgnoreCase);

    public Ds2PanelLibrary(AssetResolver? resolver, Func<string, byte[]?>? pathLoader = null)
    {
        _resolver = resolver;
        _pathLoader = pathLoader;
    }

    public static Ds2PanelLibrary FromSources(IEnumerable<string> gasSources)
    {
        var lib = new Ds2PanelLibrary(null);
        foreach (var text in gasSources) lib.AddGas(text);
        return lib;
    }

    public int TemplateCount => _templates.Count;
    public int GridCount => _grids.Count;

    public Ds2PanelLibrary LoadCommonFromResolver()
    {
        if (_resolver is null) return this;
        foreach (var name in new[]
                 {
                     "buttons.gas", "dialog_boxes.gas", "tabs.gas", "check_boxes.gas",
                     "combo_boxes.gas", "sliders.gas", "edit_boxes.gas", "list_boxes.gas",
                     "text_box.gas", "grid_images.gas",
                 })
        {
            if (_resolver.TryLoadByBasename(name, out var bytes))
                AddGas(GasDocument.DecodeText(bytes));
        }
        return this;
    }

    public void AddGas(string gasText)
    {
        GasDocument doc;
        try { doc = GasDocument.Parse(gasText); }
        catch { return; }
        foreach (var root in doc.Roots)
        {
            var (kind, name) = ParseHeader(root.Header);
            if (kind is null || string.IsNullOrEmpty(name)) continue;
            if (string.Equals(kind, "grid_image", StringComparison.OrdinalIgnoreCase))
            {
                AddGrid(root, name);
                continue;
            }
            var tpl = new Template();
            CollectAttrs(root, tpl.Attrs);
            var msgNode = root.Children.FirstOrDefault(c =>
                c.Header.TrimStart().StartsWith("messages", StringComparison.OrdinalIgnoreCase));
            if (msgNode is not null) CollectMessages(msgNode, tpl.Messages);
            _templates[name] = tpl;
        }
    }

    void AddGrid(GasNode root, string name)
    {
        var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        CollectAttrs(root, attrs);
        var tiles = new List<Ds2GridTile>();
        foreach (var child in root.Children)
        {
            if (!child.Header.TrimStart().StartsWith("t:tile", StringComparison.OrdinalIgnoreCase))
                continue;
            var ta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            CollectAttrs(child, ta);
            string tex = (ta.TryGetValue("texture", out var t) ? Unquote(t) : null) ?? "";
            if (tex.Length == 0) continue;
            Ds2UiRect? uv = ta.TryGetValue("uvcoords", out var u) ? ParseRect(u) : null;
            tiles.Add(new Ds2GridTile { Texture = tex, Uv = uv });
        }
        _grids[name] = new Ds2GridImage
        {
            Name = name,
            GridType = attrs.TryGetValue("grid_type", out var g) ? g.Trim() : "three_by_three",
            Tiles = tiles,
        };
    }

    public Ds2GridImage? Grid(string? name) =>
        name is not null && _grids.TryGetValue(name, out var g) ? g : null;

    public Ds2PanelDocument? LoadByBasename(string basename)
    {
        if (_cache.TryGetValue(basename, out var cached)) return cached;
        Ds2PanelDocument? doc = null;
        if (_resolver is not null && _resolver.TryLoadByBasename(basename, out var bytes))
            doc = LoadText(GasDocument.DecodeText(bytes), basename);
        _cache[basename] = doc;
        return doc;
    }

    public Ds2PanelDocument? LoadByPath(string path)
    {
        if (_cache.TryGetValue(path, out var cached)) return cached;
        Ds2PanelDocument? doc = null;
        var bytes = _pathLoader?.Invoke(path);
        if (bytes is not null && bytes.Length > 0)
            doc = LoadText(GasDocument.DecodeText(bytes), path);
        _cache[path] = doc;
        return doc;
    }

    public Ds2PanelDocument LoadText(string gasText, string sourceName = "")
    {
        var doc = GasDocument.Parse(gasText);
        GasNode? root = doc.Roots.Count > 0 ? doc.Roots[0] : null;
        if (root is null)
            return new Ds2PanelDocument { Name = sourceName };
        var ra = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        CollectAttrs(root, ra);
        float aw = ra.TryGetValue("intended_resolution_width", out var w)
            && float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out var fw) ? fw : 800f;
        float ah = ra.TryGetValue("intended_resolution_height", out var h)
            && float.TryParse(h, NumberStyles.Float, CultureInfo.InvariantCulture, out var fh) ? fh : 600f;
        var widgets = new List<Ds2PanelWidget>();
        foreach (var child in root.Children)
            Walk(child, "", null, true, true, widgets);
        return new Ds2PanelDocument
        {
            Name = sourceName,
            AuthoredWidth = aw,
            AuthoredHeight = ah,
            Centered = ra.TryGetValue("centered", out var c) ? c.Trim() : null,
            Widgets = widgets
                .Select((w, i) => (W: w, I: i))
                .OrderBy(x => x.W.DrawOrder).ThenBy(x => x.I)
                .Select(x => x.W).ToList(),
        };
    }
}
