using System.Globalization;

namespace SiegeFX.Core.Assets;

/// <summary>One [t:template,n:ui_*] frontend 3D element from ui.gas.</summary>
public sealed class Ds2FrontendSceneTemplate
{
    public required string Name { get; init; }
    public string Model { get; init; } = "";
    public string? TextureOverride0 { get; init; }
    public string? InitialChore { get; init; }
    public IReadOnlyList<string> AnimFiles { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Parses /world/contentdb/templates/ui/ui.gas: the frontend 3D element
/// templates (beach scene, banners, placards, fire placard) with their mesh
/// names, texture overrides and chore animation clips.
/// </summary>
public sealed class Ds2FrontendSceneConfig
{
    readonly Dictionary<string, Ds2FrontendSceneTemplate> _templates =
        new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, Ds2FrontendSceneTemplate> Templates => _templates;

    public Ds2FrontendSceneTemplate? Get(string name) =>
        _templates.TryGetValue(name, out var t) ? t : null;

    public const string BeachScene = "ui_beach_scene";
    public const string Banner1 = "ui_banner_1";
    public const string Banner2 = "ui_banner_2";
    public const string Placards = "ui_placards";
    public const string FirePlacard = "ui_fire_placard";

    public static Ds2FrontendSceneConfig Load(byte[] gasBytes) =>
        Parse(GasDocument.DecodeText(gasBytes));

    public static Ds2FrontendSceneConfig Parse(string gasText) =>
        Parse(GasDocument.Parse(gasText));

    public static Ds2FrontendSceneConfig Parse(GasDocument doc)
    {
        var result = new Ds2FrontendSceneConfig();
        foreach (var node in doc.Roots)
        {
            var name = ParseTemplateName(node.Header);
            if (name is null) continue;
            if (!name.StartsWith("ui_", StringComparison.OrdinalIgnoreCase)) continue;
            var aspect = node.Children.FirstOrDefault(c =>
                c.Header.Trim().Equals("aspect", StringComparison.OrdinalIgnoreCase));
            if (aspect is null) continue;
            var aspectAttrs = Attrs(aspect);
            if (!aspectAttrs.TryGetValue("model", out var model) || string.IsNullOrWhiteSpace(model))
                continue;
            string? texOverride = null;
            var textures = aspect.Children.FirstOrDefault(c =>
                c.Header.Trim().Equals("textures", StringComparison.OrdinalIgnoreCase));
            if (textures is not null)
            {
                var ta = Attrs(textures);
                if (ta.TryGetValue("0", out var v) && !string.IsNullOrWhiteSpace(v)) texOverride = v.Trim();
            }
            var body = node.Children.FirstOrDefault(c =>
                c.Header.Trim().Equals("body", StringComparison.OrdinalIgnoreCase));
            string? chore = null;
            var anims = new List<string>();
            if (body is not null)
            {
                var ba = Attrs(body);
                if (ba.TryGetValue("initial_chore", out var ic)) chore = ic.Trim();
                var dict = body.Children.FirstOrDefault(c =>
                    c.Header.Trim().Equals("chore_dictionary", StringComparison.OrdinalIgnoreCase));
                if (dict is not null)
                {
                    foreach (var choreNode in dict.Children)
                    {
                        var files = choreNode.Children.FirstOrDefault(c =>
                            c.Header.Trim().Equals("anim_files", StringComparison.OrdinalIgnoreCase));
                        if (files is null) continue;
                        foreach (var attr in files.Attributes)
                        {
                            var anim = attr.Value.Trim();
                            if (anim.Length > 0) anims.Add(anim);
                        }
                    }
                }
            }
            result._templates[name] = new Ds2FrontendSceneTemplate
            {
                Name = name,
                Model = model.Trim(),
                TextureOverride0 = texOverride,
                InitialChore = chore,
                AnimFiles = anims,
            };
        }
        return result;
    }

    static string? ParseTemplateName(string header)
    {
        string? name = null;
        foreach (var raw in header.Split(','))
        {
            var tok = raw.Trim();
            if (tok.StartsWith("n:", StringComparison.OrdinalIgnoreCase))
                name = tok[2..].Trim().Trim('"');
        }
        return name;
    }

    static Dictionary<string, string> Attrs(GasNode node)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in node.Attributes) d[a.Name] = a.Value.Trim();
        return d;
    }
}
