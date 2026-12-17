using System.Numerics;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>One loaded frontend 3D element (mesh, textures, clip, light set).</summary>
internal sealed class Ds2Menu3DModel : IDisposable
{
    public required string TemplateName { get; init; }
    public required AspMesh Asp { get; init; }
    public required Matrix4x4 Transform { get; init; }
    public required Ds2FrontendLightSet Lights { get; init; }
    public Ds2Menu3DStaticMesh? StaticGpu { get; init; }
    public SkinnedMesh? SkinnedGpu { get; init; }
    public PrsAnimation? Anim { get; init; }
    public Matrix4x4[] Skin { get; init; } = Array.Empty<Matrix4x4>();
    public GlTexture?[] Textures { get; init; } = Array.Empty<GlTexture?>();
    public bool Fire { get; init; }
    public bool IsSkinned => SkinnedGpu is not null;

    public void Dispose()
    {
        StaticGpu?.Dispose();
        SkinnedGpu?.Dispose();
    }
}
