using System.Globalization;
using System.Numerics;

namespace SiegeFX.Core.Assets;

public sealed partial class Ds2FrontendLights
{
    public static Ds2FrontendLights Load(byte[] gasBytes) => Parse(GasDocument.DecodeText(gasBytes));
    public static Ds2FrontendLights Parse(string gasText) => Parse(GasDocument.Parse(gasText));

    public static Ds2FrontendLights Parse(GasDocument doc)
    {
        var result = new Ds2FrontendLights();
        var container = doc.Roots.FirstOrDefault(r =>
            string.Equals(r.Header.Trim(), "frontend_lights", StringComparison.OrdinalIgnoreCase));
        var elements = container?.Children ?? doc.Roots;
        foreach (var element in elements)
        {
            var name = element.Header.Trim();
            if (name.Length == 0) continue;
            var ambience = ParseColorAttr(element, "ambience") ?? 0xFFFFFFFFu;
            var lights = new List<Ds2FrontendLight>();
            var notifications = new List<Ds2FrontendAmbienceNotification>();
            foreach (var child in element.Children)
            {
                var header = child.Header.Trim();
                if (header.StartsWith("light", StringComparison.OrdinalIgnoreCase))
                    lights.Add(ParseLight(child));
                else if (header.StartsWith("notifications", StringComparison.OrdinalIgnoreCase))
                    notifications.AddRange(ParseAmbienceNotifications(child));
            }
            result._elements[name] = new Ds2FrontendLightSet
            {
                Name = name,
                AmbienceArgb = ambience,
                Lights = lights,
                Notifications = notifications,
            };
        }
        return result;
    }
    static Ds2FrontendLight ParseLight(GasNode node)
    {
        var attrs = Attrs(node);
        string? Str(string key) => attrs.TryGetValue(key, out var v) ? v.Trim() : null;
        float ParseF(string key, float fallback)
        {
            var raw = Str(key);
            if (raw is null) return fallback;
            return float.TryParse(raw.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var f) ? f : fallback;
        }
        var type = (Str("lightsource_type") ?? "infinite").ToLowerInvariant() switch
        {
            "point" => Ds2LightSourceType.Point,
            "spot" => Ds2LightSourceType.Spot,
            _ => Ds2LightSourceType.Infinite,
        };
        var notifications = new List<Ds2FrontendLightNotification>();
        foreach (var child in node.Children)
        {
            if (!child.Header.Trim().StartsWith("notifications", StringComparison.OrdinalIgnoreCase))
                continue;
            foreach (var ev in child.Children)
            {
                var ea = Attrs(ev);
                notifications.Add(new Ds2FrontendLightNotification
                {
                    Name = ev.Header.Trim(),
                    Ramp = ParseBool(ea, "ramp"),
                    RampDuration = ParseFloat(ea, "ramp_duration", 0f),
                    StartIntensity = ParseFloat(ea, "start_intensity", 0f),
                    EndIntensity = ParseFloat(ea, "intensity", 0f),
                });
            }
        }
        return new Ds2FrontendLight
        {
            Type = type,
            ColorArgb = ParseColorAttr(node, "color") ?? 0xFFFFFFFFu,
            Direction = ParseVector(Str("direction")),
            Position = ParseVector(Str("position")),
            Intensity = ParseF("intensity", 1f),
            InnerCone = ParseF("inner_cone", 0f),
            OuterCone = ParseF("outer_cone", 0f),
            InnerRadius = ParseF("inner_radius", 0f),
            OuterRadius = ParseF("outer_radius", 0f),
            Notifications = notifications,
        };
    }
    static IEnumerable<Ds2FrontendAmbienceNotification> ParseAmbienceNotifications(GasNode node)
    {
        foreach (var ev in node.Children)
        {
            var attrs = Attrs(ev);
            yield return new Ds2FrontendAmbienceNotification
            {
                Name = ev.Header.Trim(),
                Ramp = ParseBool(attrs, "ramp"),
                RampDuration = ParseFloat(attrs, "ramp_duration", 0f),
                StartAmbienceArgb = ParseColor(Str(attrs, "start_ambience")) ?? 0u,
                AmbienceArgb = ParseColor(Str(attrs, "ambience")) ?? 0u,
            };
        }
    }
    static Dictionary<string, string> Attrs(GasNode node)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in node.Attributes) d[a.Name] = a.Value.Trim();
        return d;
    }

    static string? Str(Dictionary<string, string> attrs, string key) =>
        attrs.TryGetValue(key, out var v) ? v.Trim() : null;
    static uint? ParseColorAttr(GasNode node, string key) => ParseColor(Str(Attrs(node), key));

    internal static uint? ParseColor(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var s = raw.Trim();
        bool hex = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (hex) s = s[2..];
        if (uint.TryParse(s, hex ? NumberStyles.HexNumber : NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var v)) return v;
        return null;
    }
    static Vector3 ParseVector(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Vector3.Zero;
        var parts = raw.Split(',');
        static float F(string s) => float.TryParse(s.Trim(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out var f) ? f : 0f;
        return new Vector3(
            parts.Length > 0 ? F(parts[0]) : 0f,
            parts.Length > 1 ? F(parts[1]) : 0f,
            parts.Length > 2 ? F(parts[2]) : 0f);
    }
    static bool ParseBool(Dictionary<string, string> attrs, string key)
    {
        var s = Str(attrs, key);
        return s is not null && (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1");
    }
    static float ParseFloat(Dictionary<string, string> attrs, string key, float fallback)
    {
        var s = Str(attrs, key);
        return s is not null && float.TryParse(s, NumberStyles.Float,
            CultureInfo.InvariantCulture, out var f) ? f : fallback;
    }
}
