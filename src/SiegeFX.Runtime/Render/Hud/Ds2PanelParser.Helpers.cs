using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2PanelLibrary
{
    internal static void CollectAttrs(GasNode node, Dictionary<string, string> sink)
    {
        foreach (var a in node.Attributes)
            if (!a.Name.StartsWith("skrit", StringComparison.OrdinalIgnoreCase))
                sink[a.Name] = a.Value.Trim();
    }

    internal static void CollectMessages(GasNode node, Dictionary<string, string> sink)
    {
        foreach (var a in node.Attributes) sink[a.Name] = a.Value.Trim();
    }

    internal static string? Extract(IReadOnlyDictionary<string, string> messages, string key, string verb)
    {
        if (!messages.TryGetValue(key, out var msg)) return null;
        int p = msg.IndexOf(verb + "(", StringComparison.OrdinalIgnoreCase);
        if (p < 0) return null;
        p += verb.Length + 1;
        int end = msg.IndexOf(')', p);
        return end > p ? msg[p..end].Trim().Trim('"') : null;
    }

    internal static string? ActionCall(string? msg)
    {
        if (string.IsNullOrEmpty(msg)) return null;
        foreach (var verb in new[] { "notify(", "call(" })
        {
            int p = msg.IndexOf(verb, StringComparison.OrdinalIgnoreCase);
            if (p < 0) continue;
            p += verb.Length;
            int end = msg.IndexOfAny(new[] { ')', '(' }, p);
            if (end > p) return msg[p..end].Trim();
        }
        return null;
    }

    internal static Ds2UiRect? ParseRect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var parts = value.Split(',');
        if (parts.Length < 4) return null;
        static float F(string s) => float.TryParse(s.Trim(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out var v) ? v : 0f;
        return new Ds2UiRect(F(parts[0]), F(parts[1]), F(parts[2]), F(parts[3]));
    }

    internal static string? Unquote(string? value)
    {
        if (value is null) return null;
        var s = value.Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') return s[1..^1];
        return s;
    }
}
