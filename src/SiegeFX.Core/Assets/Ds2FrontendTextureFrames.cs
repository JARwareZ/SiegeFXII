using System.Globalization;

namespace SiegeFX.Core.Assets;

/// <summary>Frame-flip animation parsed from a TSD .gas sidecar (e.g. fire_placard).</summary>
public sealed class Ds2FrontendTextureFrames
{
    public required string Name { get; init; }
    public IReadOnlyList<string> Textures { get; init; } = Array.Empty<string>();
    public float SecondsPerFrame { get; init; }

    public static Ds2FrontendTextureFrames? Parse(string gasText, string recordName)
    {
        var doc = GasDocument.Parse(gasText);
        foreach (var root in doc.Roots)
        {
            if (!HeaderName(root.Header, recordName)) continue;
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in root.Attributes) attrs[a.Name] = a.Value.Trim();
            var textures = new List<string>();
            for (int i = 1; i <= 128; i++)
            {
                if (!attrs.TryGetValue("layer1texture" +
                        i.ToString(CultureInfo.InvariantCulture), out var t)) break;
                if (!string.IsNullOrWhiteSpace(t)) textures.Add(t.Trim());
            }
            float spf = 0f;
            if (attrs.TryGetValue("layer1secondsperframe", out var rawSpf))
                float.TryParse(rawSpf, NumberStyles.Float, CultureInfo.InvariantCulture, out spf);
            return new Ds2FrontendTextureFrames
            {
                Name = recordName,
                Textures = textures,
                SecondsPerFrame = spf,
            };
        }
        return null;
    }

    static bool HeaderName(string header, string expected)
    {
        foreach (var raw in header.Split(','))
        {
            var tok = raw.Trim();
            if (tok.StartsWith("n:", StringComparison.OrdinalIgnoreCase) &&
                tok[2..].Trim().Trim('"').Equals(expected, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public string? TextureAt(double timeSeconds)
    {
        if (Textures.Count == 0) return null;
        if (Textures.Count == 1 || SecondsPerFrame <= 0f) return Textures[0];
        int frame = (int)Math.Floor(timeSeconds / SecondsPerFrame);
        frame = ((frame % Textures.Count) + Textures.Count) % Textures.Count;
        return Textures[frame];
    }
}
