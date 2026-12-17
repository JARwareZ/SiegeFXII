using System.Globalization;

namespace SiegeFX.Core.Assets;

/// <summary>
/// Typed data of a DS2 [t:object_view,...] UI widget (camera and rotation
/// knobs used by the frontend 3D preview views).
/// </summary>
public sealed class Ds2FrontendObjectView
{
    public required string Name { get; init; }
    public string? Group { get; init; }
    public Ds2UiRect Rect { get; init; }
    public bool CamAutoCenter { get; init; }
    public bool CamAutoReset { get; init; }
    public bool CamRightButtonRotate { get; init; }
    public bool CamUserRotate { get; init; }
    public bool Consumable { get; init; }
    public float CamPosInitZ { get; init; }
    public float CamPosMaxZ { get; init; }
    public float CamPosZ { get; init; }
    public float CamPosZoomInZ { get; init; }
    public float CamPosZoomOutZ { get; init; }
    public float ObjRotStepY { get; init; }
    public bool ObjFeetPlantWithScale { get; init; }
    public bool ObjUpdateCenter { get; init; }

    /// <summary>Parses every object_view widget in a UI GAS document.</summary>
    public static IReadOnlyList<Ds2FrontendObjectView> Parse(string gasText) =>
        Parse(GasDocument.Parse(gasText));

    public static IReadOnlyList<Ds2FrontendObjectView> Parse(GasDocument doc)
    {
        var sink = new List<Ds2FrontendObjectView>();
        foreach (var root in doc.Roots) Walk(root, sink);
        return sink;
    }

    public static Ds2FrontendObjectView? Find(IReadOnlyList<Ds2FrontendObjectView> views, string name) =>
        views.FirstOrDefault(v => string.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase));

    static void Walk(GasNode node, List<Ds2FrontendObjectView> sink)
    {
        var header = node.Header.Split(',');
        bool isObjectView = false;
        string? name = null;
        foreach (var raw in header)
        {
            var tok = raw.Trim();
            if (tok.StartsWith("t:", StringComparison.OrdinalIgnoreCase) &&
                tok[2..].Trim().Equals("object_view", StringComparison.OrdinalIgnoreCase))
                isObjectView = true;
            else if (tok.StartsWith("n:", StringComparison.OrdinalIgnoreCase))
                name = tok[2..].Trim().Trim('"');
        }
        if (isObjectView)
        {
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var a in node.Attributes) attrs[a.Name] = a.Value.Trim();
            sink.Add(new Ds2FrontendObjectView
            {
                Name = name ?? "",
                Group = Str(attrs, "group"),
                Rect = ParseRect(Str(attrs, "rect")) ?? new Ds2UiRect(0, 0, 0, 0),
                CamAutoCenter = Bool(attrs, "cam_auto_center"),
                CamAutoReset = Bool(attrs, "cam_auto_reset"),
                CamRightButtonRotate = Bool(attrs, "cam_right_button_rotate"),
                CamUserRotate = Bool(attrs, "cam_user_rotate"),
                Consumable = Bool(attrs, "consumable"),
                CamPosInitZ = Float(attrs, "cam_pos_init_z"),
                CamPosMaxZ = Float(attrs, "cam_pos_max_z"),
                CamPosZ = Float(attrs, "cam_pos_z"),
                CamPosZoomInZ = Float(attrs, "cam_pos_zoom_in_z"),
                CamPosZoomOutZ = Float(attrs, "cam_pos_zoom_out_z"),
                ObjRotStepY = Float(attrs, "obj_rot_step_y"),
                ObjFeetPlantWithScale = Bool(attrs, "obj_feet_plant_with_scale"),
                ObjUpdateCenter = Bool(attrs, "obj_update_center"),
            });
        }
        foreach (var child in node.Children) Walk(child, sink);
    }

    static string? Str(Dictionary<string, string> attrs, string key) =>
        attrs.TryGetValue(key, out var v) ? v : null;

    static bool Bool(Dictionary<string, string> attrs, string key)
    {
        var s = Str(attrs, key);
        return s is not null && (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1");
    }

    static float Float(Dictionary<string, string> attrs, string key)
    {
        var s = Str(attrs, key);
        return s is not null && float.TryParse(s, NumberStyles.Float,
            CultureInfo.InvariantCulture, out var f) ? f : 0f;
    }

    static Ds2UiRect? ParseRect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var parts = value.Split(',');
        if (parts.Length < 4) return null;
        static float F(string s) => float.TryParse(s.Trim(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out var v) ? v : 0f;
        return new Ds2UiRect(F(parts[0]), F(parts[1]), F(parts[2]), F(parts[3]));
    }
}
