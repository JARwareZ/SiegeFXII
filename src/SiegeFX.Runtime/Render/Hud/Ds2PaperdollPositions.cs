using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>One authored camera preset from DS2's
/// /ui/config/paperdoll_positions/paperdoll_positions.gas.</summary>
internal readonly record struct Ds2PaperdollPosition(
    int Width, int Height, float X, float Y, float Distance,
    float StoreOffset, float XDockbarOffset, float YDockbarOffset);

/// <summary>Parsed DS2 paperdoll camera positions keyed by target resolution.</summary>
internal sealed class Ds2PaperdollPositions
{
    public IReadOnlyList<Ds2PaperdollPosition> Entries { get; }

    Ds2PaperdollPositions(IReadOnlyList<Ds2PaperdollPosition> entries) => Entries = entries;

    public static Ds2PaperdollPositions Parse(string? gasText)
    {
        if (string.IsNullOrWhiteSpace(gasText))
            return new Ds2PaperdollPositions(Array.Empty<Ds2PaperdollPosition>());
        GasDocument doc;
        try { doc = GasDocument.Parse(gasText); }
        catch { return new Ds2PaperdollPositions(Array.Empty<Ds2PaperdollPosition>()); }
        var list = new List<Ds2PaperdollPosition>();
        foreach (var root in doc.Roots)
            Walk(root, list);
        return new Ds2PaperdollPositions(list
            .OrderBy(p => p.Width).ThenBy(p => p.Height).ToList());
    }

    static void Walk(GasNode node, List<Ds2PaperdollPosition> sink)
    {
        var kind = "";
        foreach (var raw in node.Header.Split(','))
        {
            var tok = raw.Trim();
            if (tok.StartsWith("t:", StringComparison.OrdinalIgnoreCase)) kind = tok[2..].Trim();
        }
        if (string.Equals(kind, "res_pos", StringComparison.OrdinalIgnoreCase))
        {
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Ds2PanelLibrary.CollectAttrs(node, attrs);
            if (attrs.TryGetValue("width", out var ws)
                && attrs.TryGetValue("height", out var hs)
                && int.TryParse(ws.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int w)
                && int.TryParse(hs.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int h))
            {
                float F(string k) => attrs.TryGetValue(k, out var v)
                    && float.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f)
                    ? f : 0f;
                sink.Add(new Ds2PaperdollPosition(w, h, F("x"), F("y"), F("distance"),
                    F("store_offset"), F("x_dockbar_offset"), F("y_dockbar_offset")));
            }
            return;
        }
        foreach (var child in node.Children) Walk(child, sink);
    }

    public Ds2PaperdollPosition? ForViewport(int width, int height)
    {
        if (Entries.Count == 0) return null;
        foreach (var e in Entries)
            if (e.Width == width && e.Height == height) return e;
        Ds2PaperdollPosition? best = null;
        int bestScore = int.MaxValue;
        foreach (var e in Entries)
        {
            int score = Math.Abs(e.Width - width) + Math.Abs(e.Height - height);
            if (score < bestScore) { bestScore = score; best = e; }
        }
        return best;
    }
}
