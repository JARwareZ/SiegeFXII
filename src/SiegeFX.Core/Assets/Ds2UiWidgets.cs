namespace SiegeFX.Core.Assets;

/// <summary>Rect in DS2 UI authored coordinates (800x600 space, top-left origin).</summary>
public readonly record struct Ds2UiRect(float X0, float Y0, float X1, float Y1)
{
    public float Width => X1 - X0;
    public float Height => Y1 - Y0;
    public bool Contains(float x, float y) => x >= X0 && x < X1 && y >= Y0 && y < Y1;
}

/// <summary>Uniform viewport transform for an 800x600 authored DS2 interface.</summary>
public readonly record struct Ds2UiTransform(float Scale, float OffsetX, float OffsetY)
{
    public static Ds2UiTransform Fit(int viewportW, int viewportH,
        float authoredW = 800f, float authoredH = 600f)
    {
        float scale = MathF.Min(viewportW / authoredW, viewportH / authoredH);
        return new(scale, (viewportW - authoredW * scale) * 0.5f,
            (viewportH - authoredH * scale) * 0.5f);
    }

    public Ds2UiRect Map(Ds2UiRect r) => new(
        OffsetX + r.X0 * Scale, OffsetY + r.Y0 * Scale,
        OffsetX + r.X1 * Scale, OffsetY + r.Y1 * Scale);

    public (float X, float Y) Unmap(float px, float py) =>
        ((px - OffsetX) / Scale, (py - OffsetY) / Scale);
}

public enum Ds2UiWidgetKind
{
    Button, Text, Window, TextBox, ObjectView, StatusBar, Itemslot,
    RadioButton, Checkbox, Slider, SelectionTexture, Dockbar, Listener, Other
}

/// <summary>One widget from a DS2 interface GAS file (main_menu.gas et al.).</summary>
public sealed class Ds2UiWidget
{
    public string Name { get; init; } = "";
    public Ds2UiWidgetKind Kind { get; init; }
    public string? Group { get; init; }
    public int DrawOrder { get; init; }
    public Ds2UiRect Rect { get; init; }
    public Ds2UiRect? ParentButtonRect { get; init; }
    public string? Texture { get; init; }
    public Ds2UiRect? Uv { get; init; }
    public bool TileUv { get; init; }
    public string? FontType { get; init; }
    public string? Text { get; init; }
    public string Justify { get; init; } = "left";
    public string? HelpText { get; init; }
    public string? Action { get; init; }
    public string? HoverTexture { get; init; }
    public string? DownTexture { get; init; }
    public string? UpTexture { get; init; }
    public string? DisabledTexture { get; init; }
    public string? CheckedTexture { get; init; }
    public string? CheckedHoverTexture { get; init; }
    public string? CheckedDownTexture { get; init; }
    public bool Visible { get; init; } = true;
    public string? ParentName { get; init; }
    public int RightAnchor { get; init; }
    public int BottomAnchor { get; init; }
    public bool StretchX { get; init; }
    public float Alpha { get; init; } = 1f;
    public string? DynamicEdge { get; init; }
    public string? Layer { get; init; }
    public string? SlotType { get; init; }
    public string? RadioGroup { get; init; }
    public IReadOnlyDictionary<string, string> Messages { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public string? CheckAction { get; init; }
    public string? UncheckAction { get; init; }
    public bool HasGroup(string group)
    {
        if (string.IsNullOrEmpty(Group)) return false;
        foreach (var part in Group.Split(','))
            if (string.Equals(part.Trim(), group, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}

