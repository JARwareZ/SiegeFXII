using System.Globalization;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2PanelLibrary
{
    void Walk(GasNode node, string inheritedGroup, Ds2UiRect? parentButton,
        bool parentVisible, bool parentEnabled, List<Ds2PanelWidget> sink)
    {
        var (kind, name) = ParseHeader(node.Header);
        if (kind is null) return; // messages, skrit, selection_box, prompt, etc.
        var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var messages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var msgNode = node.Children.FirstOrDefault(c =>
            c.Header.TrimStart().StartsWith("messages", StringComparison.OrdinalIgnoreCase));
        if (msgNode is not null) CollectMessages(msgNode, messages);
        CollectAttrs(node, attrs);
        if (attrs.TryGetValue("common_template", out var tplName)
            && !string.IsNullOrWhiteSpace(tplName)
            && !tplName.Trim().Equals("none", StringComparison.OrdinalIgnoreCase)
            && _templates.TryGetValue(tplName.Trim(), out var tpl))
        {
            var merged = new Dictionary<string, string>(tpl.Attrs, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in attrs) merged[kv.Key] = kv.Value;
            attrs = merged;
            var mergedMsgs = new Dictionary<string, string>(tpl.Messages, StringComparer.OrdinalIgnoreCase);
            foreach (var kv in messages)
            {
                if (mergedMsgs.TryGetValue(kv.Key, out var baseMsg)
                    && (baseMsg.Contains("loadtexture(", StringComparison.OrdinalIgnoreCase)
                        || baseMsg.Contains("loadgridimage(", StringComparison.OrdinalIgnoreCase))
                    && !(kv.Value.Contains("loadtexture(", StringComparison.OrdinalIgnoreCase)
                        || kv.Value.Contains("loadgridimage(", StringComparison.OrdinalIgnoreCase)))
                    mergedMsgs[kv.Key] = kv.Value + " & " + baseMsg;
                else
                    mergedMsgs[kv.Key] = kv.Value;
            }
            messages = mergedMsgs;
        }
        string? Str(string key) => attrs.TryGetValue(key, out var v) ? Unquote(v) : null;
        int Int(string key, int fallback = 0) =>
            attrs.TryGetValue(key, out var v)
            && int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : fallback;
        float Float(string key, float fallback = 0f) =>
            attrs.TryGetValue(key, out var v)
            && float.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : fallback;
        bool Bool(string key, bool fallback) =>
            attrs.TryGetValue(key, out var v)
                ? bool.TryParse(v.Trim(), out var b) ? b : fallback : fallback;

        string? StateTex(string key) => Extract(messages, key, "loadtexture");
        string? StateGrid(string key) => Extract(messages, key, "loadgridimage");
        var group = Str("group") ?? inheritedGroup;
        var rect = ParseRect(attrs.TryGetValue("rect", out var rv) ? rv : null)
                   ?? new Ds2UiRect(0, 0, 0, 0);
        var visible = parentVisible && Bool("visible", true) && !string.Equals(Str("enabled"), "false",
            StringComparison.OrdinalIgnoreCase);
        var enabled = parentEnabled && Bool("enabled", true);
        var w = new Ds2PanelWidget
        {
            Name = name ?? "",
            HeaderKind = kind,
            Kind = MapKind(kind),
            Group = group,
            DrawOrder = Int("draw_order"),
            Rect = rect,
            Uv = ParseRect(attrs.TryGetValue("uvcoords", out var uv) ? uv : null),
            TileUv = string.Equals(Str("wrap_mode"), "tiled", StringComparison.OrdinalIgnoreCase),
            Texture = Str("texture"),
            GridBackground = Str("gi_background"),
            HoverTexture = StateTex("onrollover"),
            DownTexture = StateTex("onlbuttondown"),
            DisabledTexture = StateTex("none") ?? StateTex("disable"),
            CheckedTexture = StateTex("oncheck") ?? StateTex("onlbuttonupchecked"),
            CheckedHoverTexture = StateTex("onrolloverchecked"),
            CheckedDownTexture = StateTex("onlbuttondownchecked"),
            CheckTexture = Str("check_texture"),
            HoverGrid = StateGrid("onrollover"),
            DownGrid = StateGrid("onlbuttondown"),
            DisabledGrid = StateGrid("none") ?? StateGrid("disable"),
            CheckedGrid = StateGrid("oncheck") ?? StateGrid("onlbuttonupchecked"),
            CheckedHoverGrid = StateGrid("onrolloverchecked"),
            CheckedDownGrid = StateGrid("onlbuttondownchecked"),
            FontType = Str("font_type"),
            Text = Str("text"),
            Justify = (Str("justify") ?? "left").Trim().ToLowerInvariant(),
            HelpText = Str("help_text"),
            Action = new[] { "onbuttonpress", "onlbuttondown", "onlbuttonup", "oncheck", "onuncheck" }
                .Select(k => messages.TryGetValue(k, out var m) ? ActionCall(m) : null)
                .FirstOrDefault(a => a is not null),
            ParentName = null,
            ParentButtonRect = MapKind(kind) == Ds2PanelKind.Text ? parentButton : null,
            Rotation = Float("rotate_angle"),
            Visible = visible,
            Enabled = enabled,
            Active = Bool("active", false),
            Alpha = Float("alpha", 1f),
            MaxWidth = Int("max_width"),
            MaxHeight = Int("max_height"),
            CenterHeight = Bool("center_height", false),
            FixedLocation = Bool("fixed_location", false),
            Messages = new Dictionary<string, string>(messages, StringComparer.OrdinalIgnoreCase),
        };
        // Keep parent name through the widget tree: callers rely on button
        // identity for very few panels, and the draw list has no parent links.
        _ = w.ParentName;
        sink.Add(w);

        var childButton = w.Kind == Ds2PanelKind.Button || w.Kind == Ds2PanelKind.Tab
            ? rect : parentButton;
        foreach (var child in node.Children)
        {
            if (ReferenceEquals(child, msgNode)) continue;
            Walk(child, group, childButton, visible, enabled, sink);
        }
    }

    internal static (string? Kind, string? Name) ParseHeader(string header)
    {
        string? kind = null, name = null;
        foreach (var raw in header.Split(','))
        {
            var tok = raw.Trim();
            if (tok.StartsWith("t:", StringComparison.OrdinalIgnoreCase)) kind = tok[2..].Trim();
            else if (tok.StartsWith("n:", StringComparison.OrdinalIgnoreCase)) name = tok[2..].Trim().Trim('"');
        }
        return (kind, name);
    }

    static Ds2PanelKind MapKind(string kind) => kind.ToLowerInvariant() switch
    {
        "window" => Ds2PanelKind.Window,
        "button" => Ds2PanelKind.Button,
        "text" => Ds2PanelKind.Text,
        "text_box" => Ds2PanelKind.TextBox,
        "dialog_box" => Ds2PanelKind.DialogBox,
        "tab" => Ds2PanelKind.Tab,
        "checkbox" => Ds2PanelKind.Checkbox,
        "combo_box" => Ds2PanelKind.ComboBox,
        "listbox" => Ds2PanelKind.ListBox,
        "edit_box" => Ds2PanelKind.EditBox,
        "slider" => Ds2PanelKind.Slider,
        "radio_button" => Ds2PanelKind.RadioButton,
        "selection_texture" => Ds2PanelKind.SelectionTexture,
        _ => Ds2PanelKind.Other,
    };
}
