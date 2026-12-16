namespace SiegeFX.Core.Assets;

/// <summary>
/// UV convention helpers for DS2 interface GAS files. GAS <c>uvcoords</c>
/// use the game's bottom-up texture space (V=0 is the bottom row of the
/// image), while <see cref="SiegeFX.Runtime.Render.Hud.IconRenderer"/> takes
/// visual top-down UVs (V=0 is the top row) and performs the GL flip itself.
/// Every DS2 UI path must convert GAS UVs through this helper exactly once,
/// otherwise textures render vertically mirrored or sample the wrong strip.
/// </summary>
public static class Ds2UiUv
{
    public static readonly Ds2UiRect Full = new(0f, 0f, 1f, 1f);

    /// <summary>Convert GAS bottom-up UVs to visual top-down UVs.</summary>
    public static Ds2UiRect ToVisualTopDown(Ds2UiRect gasUv) =>
        new(gasUv.X0, 1f - gasUv.Y1, gasUv.X1, 1f - gasUv.Y0);
}
