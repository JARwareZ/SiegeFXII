using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>Widget kinds authored in a DS2 interface GAS file.</summary>
internal enum Ds2PanelKind
{
    Window, Button, Text, TextBox, DialogBox, Tab, Checkbox, ComboBox,
    ListBox, EditBox, Slider, RadioButton, SelectionTexture, Other
}

/// <summary>One tile of a DS2 three-by-three/three-by-one grid image.</summary>
internal sealed class Ds2GridTile
{
    public string Texture { get; init; } = "";
    public Ds2UiRect? Uv { get; init; }
}

/// <summary>A DS2 grid_image entry from /ui/config/grid_images/grid_images.gas.</summary>
internal sealed class Ds2GridImage
{
    public string Name { get; init; } = "";
    public string GridType { get; init; } = "three_by_three";
    public IReadOnlyList<Ds2GridTile> Tiles { get; init; } = Array.Empty<Ds2GridTile>();
}

/// <summary>A parsed, template-resolved DS2 interface widget.</summary>
internal sealed class Ds2PanelWidget
{
    public string Name { get; init; } = "";
    public string HeaderKind { get; init; } = "";
    public Ds2PanelKind Kind { get; init; }
    public string Group { get; init; } = "";
    public int DrawOrder { get; init; }
    public Ds2UiRect Rect { get; init; }
    public Ds2UiRect? Uv { get; init; }
    public bool TileUv { get; init; }
    public string? Texture { get; init; }
    public string? GridBackground { get; init; }
    public string? HoverTexture { get; init; }
    public string? DownTexture { get; init; }
    public string? DisabledTexture { get; init; }
    public string? CheckedTexture { get; init; }
    public string? CheckedHoverTexture { get; init; }
    public string? CheckedDownTexture { get; init; }
    public string? CheckTexture { get; init; }
    public string? HoverGrid { get; init; }
    public string? DownGrid { get; init; }
    public string? DisabledGrid { get; init; }
    public string? CheckedGrid { get; init; }
    public string? CheckedHoverGrid { get; init; }
    public string? CheckedDownGrid { get; init; }
    public string? FontType { get; init; }
    public string? Text { get; init; }
    public string Justify { get; init; } = "left";
    public string? HelpText { get; init; }
    public string? Action { get; init; }
    public string? ParentName { get; init; }
    public Ds2UiRect? ParentButtonRect { get; init; }
    public float Rotation { get; init; }
    public bool Visible { get; init; } = true;
    public bool Enabled { get; init; } = true;
    public bool Active { get; init; }
    public float Alpha { get; init; } = 1f;
    public int MaxWidth { get; init; }
    public int MaxHeight { get; init; }
    public bool CenterHeight { get; init; }
    public bool FixedLocation { get; init; }
    public IReadOnlyDictionary<string, string> Messages { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public bool IsActionable =>
        !string.IsNullOrEmpty(Action) || Kind is Ds2PanelKind.Button
            or Ds2PanelKind.Tab or Ds2PanelKind.Checkbox or Ds2PanelKind.ComboBox
            or Ds2PanelKind.Slider;

    public bool HasGroup(string group)
    {
        if (string.IsNullOrEmpty(Group)) return false;
        foreach (var part in Group.Split(','))
            if (string.Equals(part.Trim(), group, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}

/// <summary>A parsed DS2 panel GAS document with template/grid resolution.</summary>
internal sealed class Ds2PanelDocument
{
    public string Name { get; init; } = "";
    public float AuthoredWidth { get; init; } = 800f;
    public float AuthoredHeight { get; init; } = 600f;
    public string? Centered { get; init; }
    public IReadOnlyList<Ds2PanelWidget> Widgets { get; init; } = Array.Empty<Ds2PanelWidget>();
    private readonly Dictionary<string, Ds2PanelWidget> _byName = new(StringComparer.OrdinalIgnoreCase);

    public Ds2PanelWidget? Find(string name)
    {
        if (_byName.Count == 0)
            foreach (var w in Widgets) _byName[w.Name] = w;
        return name.Length > 0 && _byName.TryGetValue(name, out var found) ? found : null;
    }
}
