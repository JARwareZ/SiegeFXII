using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>One playable DS2 hero race from /world/global/ui/race_descriptions.gas.
/// ScreenName and Description are the authored UI strings; the template map
/// names the DS2 hero templates in Logic heroes_ds2.gas that implement the race.</summary>
internal sealed record Ds2FrontendRace(
    string Key, string ScreenName, string Description, bool HasGender,
    string? MaleTemplate, string? FemaleTemplate, string? SingleTemplate)
{
    public string TemplateFor(bool female) => HasGender
        ? (female ? FemaleTemplate ?? MaleTemplate : MaleTemplate) ?? SingleTemplate ?? "hero_human_male"
        : SingleTemplate ?? "hero_human_male";

    public static IReadOnlyList<Ds2FrontendRace> ParseRaceDescriptions(string? gasText)
    {
        var list = new List<Ds2FrontendRace>();
        if (string.IsNullOrWhiteSpace(gasText)) return list;
        GasDocument doc;
        try { doc = GasDocument.Parse(gasText); }
        catch { return list; }
        foreach (var root in doc.Roots)
        {
            if (!root.Header.Trim().Equals("race_descriptions", StringComparison.OrdinalIgnoreCase))
                continue;
            foreach (var race in root.Children) list.Add(ParseRace(race));
        }
        return list;
    }

    static Ds2FrontendRace ParseRace(GasNode node)
    {
        var key = node.Header.Trim();
        var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in node.Attributes) attrs[a.Name] = a.Value.Trim();
        string? Str(string name) => attrs.TryGetValue(name, out var v) ? Unquote(v) : null;
        bool Bool(string name)
        {
            if (!attrs.TryGetValue(name, out var v)) return false;
            v = Unquote(v);
            return v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1";
        }
        var (male, female, single) = MapTemplates(key);
        bool hasGender = Bool("gender") && male is not null && female is not null;
        return new Ds2FrontendRace(key, Str("screen_name") ?? key,
            Str("description") ?? "", hasGender, male, female, single);
    }

    static (string? Male, string? Female, string? Single) MapTemplates(string key) =>
        key.ToLowerInvariant() switch
        {
            "human" => ("hero_human_male", "hero_human_female", null),
            "elf" => ("hero_elf_male", "hero_elf_female", null),
            "half_giant" => (null, null, "hero_halfgiant"),
            "dryad" => (null, null, "hero_dryad"),
            _ => (null, null, null),
        };

    static string Unquote(string value)
    {
        var s = value.Trim();
        return s.Length >= 2 && s[0] == '"' && s[^1] == '"' ? s[1..^1] : s;
    }
}
