using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Authentic DS2 main-menu 3D backdrop: loads the shipped frontend templates
/// (beach scene, dragonpod placards, banners, fire placard), their textures,
/// PRS sway clips and frontend_lights.gas light sets, then renders them behind
/// the untouched 2D main_menu.gas widgets. Any required asset failure aborts
/// the scene so the menu keeps its plain DS2 backdrop fallback.
/// </summary>
internal sealed partial class Ds2Menu3DScene : IDisposable
{
    readonly GL _gl;
    readonly AssetResolver _resolver;
    readonly Shader _shader;
    readonly List<Ds2Menu3DModel> _models = new();
    readonly Dictionary<string, GlTexture> _textures = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, GlTexture> _fireTextures = new(StringComparer.OrdinalIgnoreCase);
    Ds2FrontendTextureFrames? _fireFrames;
    int _lightCount;
    bool _disposed;

    public int ModelCount => _models.Count;
    public int SkinnedModelCount => _models.Count(m => m.IsSkinned);
    public int TextureCount => _textures.Count + _fireTextures.Count;
    public int LightCount => _lightCount;
    public int FireFrameCount => _fireFrames?.Textures.Count ?? 0;

    Ds2Menu3DScene(GL gl, AssetResolver resolver, Shader shader)
    {
        _gl = gl;
        _resolver = resolver;
        _shader = shader;
    }

    public string Summary =>
        $"models={ModelCount} skinned={SkinnedModelCount} textures={TextureCount} " +
        $"lights={LightCount} fire_frames={FireFrameCount}";

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var m in _models) m.Dispose();
        _models.Clear();
        foreach (var t in _textures.Values) t.Dispose();
        _textures.Clear();
        foreach (var t in _fireTextures.Values) t.Dispose();
        _fireTextures.Clear();
        _shader.Dispose();
    }
}
