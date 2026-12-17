using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Extra GAS attributes Ds2PanelWidget does not carry (rotation,
/// slot type, status-bar dynamic edge, radio group, index).</summary>
internal readonly record struct Ds2WidgetMeta(
    float Rotation, string? SlotType, string? DynamicEdge, string? RadioGroup,
    int Index, bool IsEquipSlot, bool Consumable, bool Visible, int DrawOrder);

/// <summary>Per-document raw GAS metadata indexed by widget name. The panel
/// library resolves templates/grids/texture states; this side table keeps the
/// few layout/state attributes the renderer needs for authentic drawing.</summary>
internal sealed class Ds2GasMeta
{
    readonly Dictionary<string, Ds2WidgetMeta> _byName = new(StringComparer.OrdinalIgnoreCase);

    public int Count => _byName.Count;

    public static Ds2GasMeta Parse(string? gasText)
    {
        var meta = new Ds2GasMeta();
        if (string.IsNullOrWhiteSpace(gasText)) return meta;
        GasDocument doc;
        try { doc = GasDocument.Parse(gasText); }
        catch { return meta; }
        foreach (var root in doc.Roots) meta.Walk(root);
        return meta;
    }

    void Walk(GasNode node)
    {
        var (kind, name) = Ds2PanelLibrary.ParseHeader(node.Header);
        if (kind is not null && !string.IsNullOrEmpty(name))
        {
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Ds2PanelLibrary.CollectAttrs(node, attrs);
            string? Str(string key) => attrs.TryGetValue(key, out var v)
                ? Ds2PanelLibrary.Unquote(v.Trim()) : null;
            int Int(string key, int fallback = -1) => attrs.TryGetValue(key, out var v)
                && int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
                ? n : fallback;
            float F(string key, float fallback = 0f) => attrs.TryGetValue(key, out var v)
                && float.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f)
                ? f : fallback;
            bool B(string key, bool fallback) => attrs.TryGetValue(key, out var v)
                ? bool.TryParse(v.Trim(), out var b) ? b : fallback : fallback;
            _byName[name!] = new Ds2WidgetMeta(
                F("rotate_angle"), Str("slot_type"), Str("dynamic_edge"),
                Str("radio_group"), Int("index"), B("is_equip_slot", false),
                B("consumable", false), B("visible", true), Int("draw_order", 0));
        }
        foreach (var child in node.Children) Walk(child);
    }

    public Ds2WidgetMeta? Find(string? name) =>
        name is not null && _byName.TryGetValue(name, out var m) ? m : null;

    public float RotationOf(string? name) => Find(name)?.Rotation ?? 0f;

    public bool IsRotated(Ds2PanelWidget w) => MathF.Abs(RotationOf(w.Name)) > 0.01f;
}
