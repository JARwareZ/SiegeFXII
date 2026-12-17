using System.Numerics;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed class Ds2PanelState
{
    private static readonly Vector4 White = Vector4.One;
    public string? HoverName { get; init; }
    public string? PressedName { get; init; }
    public Func<Ds2PanelWidget, bool>? Visible { get; init; }
    public Func<Ds2PanelWidget, bool>? Disabled { get; init; }
    public Func<Ds2PanelWidget, bool>? Checked { get; init; }
    public Func<Ds2PanelWidget, string?>? Text { get; init; }
    public Func<Ds2PanelWidget, string?>? Grid { get; init; }
    public Func<Ds2PanelWidget, string?>? Texture { get; init; }
    public Func<Ds2PanelWidget, float?>? SliderFraction { get; init; }
    public static Vector4 Ink(Vector4 tint) => Vector4.Multiply(tint, White);
}

internal sealed partial class Ds2PanelRenderer
{
    static readonly Vector4 White = Vector4.One;
    static readonly Vector4 DisabledTint = new(0.55f, 0.55f, 0.55f, 1f);
}
