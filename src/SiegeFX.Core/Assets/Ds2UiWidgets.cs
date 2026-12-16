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

/// <summary>
/// Anchor-aware layout for an 800x600 authored DS2 interface. The authored
/// space is uniformly scaled to fit the viewport; unanchored widgets sit at
/// the top-left (HUD) or inside the centered 800x600 letterbox (menu), while
/// GAS anchors pin widgets to the right/bottom edges, horizontally center
/// them, or stretch their width across the viewport.
/// </summary>
public readonly record struct Ds2UiLayout(
    float Scale, int ViewportW, int ViewportH, float OffsetX, float OffsetY,
    bool CenterUnanchored)
{
    public const float AuthoredWidth = 800f;
    public const float AuthoredHeight = 600f;

    public static Ds2UiLayout ForHud(int viewportW, int viewportH)
        => Create(viewportW, viewportH, centerUnanchored: false);

    public static Ds2UiLayout ForMenu(int viewportW, int viewportH)
        => Create(viewportW, viewportH, centerUnanchored: true);

    static Ds2UiLayout Create(int viewportW, int viewportH, bool centerUnanchored)
    {
        float scale = MathF.Min(viewportW / AuthoredWidth, viewportH / AuthoredHeight);
        float ox = centerUnanchored ? (viewportW - AuthoredWidth * scale) * 0.5f : 0f;
        float oy = centerUnanchored ? (viewportH - AuthoredHeight * scale) * 0.5f : 0f;
        return new(scale, viewportW, viewportH, ox, oy, centerUnanchored);
    }

    public Ds2UiRect Map(Ds2UiWidget w) => Map(w.Rect, w.IsRightAnchor, w.RightAnchor,
        w.IsBottomAnchor, w.BottomAnchor, w.CenterX, w.StretchX);

    public Ds2UiRect Map(Ds2UiRect r) => Map(r, false, 0, false, 0, false, false);

    public Ds2UiRect Map(Ds2UiRect r, bool isRightAnchor, int rightAnchor,
        bool isBottomAnchor, int bottomAnchor, bool centerX, bool stretchX)
    {
        float s = Scale;
        float w = r.Width * s;
        float h = r.Height * s;
        float x0, x1;
        if (stretchX)
        {
            // Keep the authored left/right margins scaled and stretch only
            // the middle (window_status_bar uses this to span the viewport).
            float left = r.X0 * s;
            float right = ViewportW - (AuthoredWidth - r.X1) * s;
            if (right < left) right = left + w;
            if (centerX)
            {
                float width = right - left;
                x0 = (ViewportW - width) * 0.5f;
                x1 = x0 + width;
            }
            else
            {
                x0 = left;
                x1 = right;
            }
        }
        else if (isRightAnchor)
        {
            x0 = ViewportW - rightAnchor * s;
            x1 = x0 + w;
        }
        else if (centerX)
        {
            x0 = (ViewportW - w) * 0.5f;
            x1 = x0 + w;
        }
        else if (CenterUnanchored)
        {
            x0 = OffsetX + r.X0 * s;
            x1 = OffsetX + r.X1 * s;
        }
        else
        {
            x0 = r.X0 * s;
            x1 = x0 + w;
        }

        float y0, y1;
        if (isBottomAnchor)
        {
            y0 = ViewportH - bottomAnchor * s;
            y1 = y0 + h;
        }
        else if (CenterUnanchored)
        {
            y0 = OffsetY + r.Y0 * s;
            y1 = OffsetY + r.Y1 * s;
        }
        else
        {
            y0 = r.Y0 * s;
            y1 = y0 + h;
        }
        return new Ds2UiRect(x0, y0, x1, y1);
    }

    /// <summary>GAS UV for a widget, widening the horizontal span of a tiled
    /// stretched widget so its texel density tracks the stretched width.</summary>
    public Ds2UiRect MapUv(Ds2UiWidget w, Ds2UiRect gasUv)
    {
        if (!w.StretchX || !w.TileUv || w.Rect.Width <= 0f) return gasUv;
        float authored = w.Rect.Width * Scale;
        if (authored <= 1e-4f) return gasUv;
        float width = Map(w).Width;
        if (width <= 0f) return gasUv;
        float factor = width / authored;
        return new(gasUv.X0, gasUv.Y0,
            gasUv.X0 + (gasUv.X1 - gasUv.X0) * factor, gasUv.Y1);
    }

    public bool Contains(Ds2UiWidget w, float px, float py) => Map(w).Contains(px, py);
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
    public bool IsRightAnchor { get; init; }
    public int RightAnchor { get; init; }
    public bool IsBottomAnchor { get; init; }
    public int BottomAnchor { get; init; }
    public bool CenterX { get; init; }
    public bool StretchX { get; init; }
    public int MaxWidth { get; init; }
    public int MaxHeight { get; init; }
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

