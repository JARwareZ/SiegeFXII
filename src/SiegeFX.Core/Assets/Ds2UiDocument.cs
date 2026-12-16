using System.Globalization;

namespace SiegeFX.Core.Assets;

/// <summary>Parses DS2 interface GAS widgets into a flat, draw-ordered list.</summary>
public sealed class Ds2UiDocument
{
    public IReadOnlyList<Ds2UiWidget> Widgets { get; }
    private Ds2UiDocument(IReadOnlyList<Ds2UiWidget> widgets) => Widgets = widgets;

    public static Ds2UiDocument Load(byte[] gasBytes) => Parse(GasDocument.Load(gasBytes));
    public static Ds2UiDocument Parse(string gasText) => Parse(GasDocument.Parse(gasText));

    public static Ds2UiDocument Parse(GasDocument doc)
    {
        var root = doc.Roots.Count > 0 ? doc.Roots[0] : null;
        if (root is null) return new(Array.Empty<Ds2UiWidget>());
        var flat = new List<(Ds2UiWidget W, int Index)>();
        int seq = 0;
        foreach (var node in root.Children)
            Walk(node, null, null, null, true, flat, ref seq);
        return new(flat.OrderBy(x => x.W.DrawOrder).ThenBy(x => x.Index)
            .Select(x => x.W).ToList());
    }

    static void Walk(GasNode node, string? inheritedGroup, Ds2UiRect? parentButton,
        string? parentName, bool parentVisible, List<(Ds2UiWidget W, int Index)> sink, ref int seq)
    {
        var (kind, name) = ParseHeader(node.Header);
        if (kind is null) return; // e.g. embedded [messages] block
        var attrs = Attrs(node);
        string? Str(string key) => attrs.TryGetValue(key, out var v) ? v : null;
        int Int(string key, int fallback = 0) => attrs.TryGetValue(key, out var v)
            && int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n : fallback;
        float Float(string key, float fallback = 0f) => attrs.TryGetValue(key, out var v)
            && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var f)
            ? f : fallback;
        bool Bool(string key, bool fallback) => attrs.TryGetValue(key, out var v)
            ? bool.TryParse(v.Trim(), out var b) ? b : fallback : fallback;

        var group = Str("group") ?? inheritedGroup;
        var rect = ParseRect(Str("rect")) ?? new Ds2UiRect(0, 0, 0, 0);
        var messages = node.Children.FirstOrDefault(c => c.Header.StartsWith("messages",
            StringComparison.OrdinalIgnoreCase));
        var msgMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (messages is not null)
            foreach (var a in messages.Attributes) msgMap[a.Name] = a.Value;
        string? Message(string key) => msgMap.TryGetValue(key, out var v) ? v : null;
        string? LoadTex(string? msg)
        {
            if (string.IsNullOrEmpty(msg)) return null;
            int p = msg.IndexOf("loadtexture(", StringComparison.OrdinalIgnoreCase);
            if (p < 0) return null;
            p += "loadtexture(".Length;
            int end = msg.IndexOf(')', p);
            return end > p ? msg[p..end].Trim() : null;
        }
        string? ActionCall(string? msg)
        {
            if (string.IsNullOrEmpty(msg)) return null;
            foreach (var verb in new[] { "call(", "notify(" })
            {
                int p = msg.IndexOf(verb, StringComparison.OrdinalIgnoreCase);
                if (p < 0) continue;
                p += verb.Length;
                int end = msg.IndexOfAny(new[] { ')', '(' }, p);
                if (end > p) return msg[p..end].Trim();
            }
            return null;
        }

        var visible = parentVisible && Bool("visible", true);
        var widget = new Ds2UiWidget
        {
            Name = name ?? "",
            Kind = kind.Value,
            Group = group,
            ParentName = parentName,
            Visible = visible,
            DrawOrder = Int("draw_order"),
            Rect = rect,
            ParentButtonRect = kind == Ds2UiWidgetKind.Text ? parentButton : null,
            Texture = Str("texture"),
            Uv = ParseRect(Str("uvcoords")),
            TileUv = string.Equals(Str("wrap_mode"), "tiled", StringComparison.OrdinalIgnoreCase),
            FontType = Str("font_type"),
            Text = Unquote(Str("text")),
            Justify = (Str("justify") ?? "left").Trim().ToLowerInvariant(),
            HelpText = Unquote(Str("help_text")),
            Action = ActionCall(Message("onbuttonpress")),
            CheckAction = ActionCall(Message("oncheck")),
            UncheckAction = ActionCall(Message("onuncheck")),
            HoverTexture = LoadTex(Message("onrollover")),
            DownTexture = LoadTex(Message("onlbuttondown")),
            UpTexture = LoadTex(Message("onlbuttonup")),
            DisabledTexture = LoadTex(Message("none")) ?? LoadTex(Message("disable")),
            CheckedTexture = LoadTex(Message("oncheck")) ?? LoadTex(Message("onlbuttonupchecked")),
            CheckedHoverTexture = LoadTex(Message("onrolloverchecked")),
            CheckedDownTexture = LoadTex(Message("onlbuttondownchecked")),
            IsRightAnchor = Bool("is_right_anchor", false),
            RightAnchor = Int("right_anchor"),
            IsBottomAnchor = Bool("is_bottom_anchor", false),
            BottomAnchor = Int("bottom_anchor"),
            CenterX = Bool("center_x", false),
            StretchX = Bool("stretch_x", false),
            MaxWidth = Int("max_width"),
            MaxHeight = Int("max_height"),
            Alpha = Float("alpha", 1f),
            DynamicEdge = Str("dynamic_edge")?.Trim().ToLowerInvariant(),
            Layer = Str("layer")?.Trim(),
            SlotType = Str("slot_type")?.Trim(),
            RadioGroup = Str("radio_group")?.Trim(),
            Messages = msgMap,
        };
        sink.Add((widget, seq++));

        var childButton = kind == Ds2UiWidgetKind.Button ? rect : parentButton;
        foreach (var child in node.Children)
        {
            if (ReferenceEquals(child, messages)) continue;
            Walk(child, group, childButton, widget.Name, visible, sink, ref seq);
        }
    }

    static Dictionary<string, string> Attrs(GasNode node)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in node.Attributes) d[a.Name] = a.Value.Trim();
        return d;
    }
    static (Ds2UiWidgetKind? Kind, string? Name) ParseHeader(string header)
    {
        Ds2UiWidgetKind? kind = null;
        string? name = null;
        foreach (var raw in header.Split(','))
        {
            var tok = raw.Trim();
            if (tok.StartsWith("t:", StringComparison.OrdinalIgnoreCase))
            {
                var t = tok[2..].Trim();
                kind = t.ToLowerInvariant() switch
                {
                    "button" => Ds2UiWidgetKind.Button,
                    "text" => Ds2UiWidgetKind.Text,
                    "window" => Ds2UiWidgetKind.Window,
                    "text_box" => Ds2UiWidgetKind.TextBox,
                    "object_view" => Ds2UiWidgetKind.ObjectView,
                    "status_bar" => Ds2UiWidgetKind.StatusBar,
                    "itemslot" => Ds2UiWidgetKind.Itemslot,
                    "radio_button" => Ds2UiWidgetKind.RadioButton,
                    "checkbox" => Ds2UiWidgetKind.Checkbox,
                    "slider" => Ds2UiWidgetKind.Slider,
                    "selection_texture" => Ds2UiWidgetKind.SelectionTexture,
                    "dockbar" => Ds2UiWidgetKind.Dockbar,
                    "listener" => Ds2UiWidgetKind.Listener,
                    _ => Ds2UiWidgetKind.Other,
                };
            }
            else if (tok.StartsWith("n:", StringComparison.OrdinalIgnoreCase))
                name = tok[2..].Trim().Trim('"');
        }
        return (kind, name);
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
    static string? Unquote(string? value)
    {
        if (value is null) return null;
        var s = value.Trim();
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') return s[1..^1];
        return s;
    }
}
