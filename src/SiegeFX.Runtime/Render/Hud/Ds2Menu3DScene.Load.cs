using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Menu3DScene
{
    static readonly Matrix4x4 YUpToZUp = Matrix4x4.CreateRotationX(MathF.PI / 2f);

    public static Ds2Menu3DScene? TryCreate(GL gl, AssetResolver resolver,
        Func<string, byte[]?>? loadLogicPath, Action<string>? log = null)
    {
        Action<string> sink = log ?? Console.WriteLine;
        Ds2Menu3DScene? scene = null;
        try
        {
            scene = new Ds2Menu3DScene(gl, resolver,
                new Shader(gl, VertexSource, FragmentSource));
            scene.Load(loadLogicPath, sink);
            sink($"[ds2-menu-3d] scene ready: {scene.Summary}");
            return scene;
        }
        catch (Exception ex)
        {
            scene?.Dispose();
            sink($"[ds2-menu-3d] 3D scene unavailable, using DS2 backdrop fallback: {ex.Message}");
            return null;
        }
    }

    void Load(Func<string, byte[]?>? loadLogicPath, Action<string> log)
    {
        var lightsBytes = LoadGas(loadLogicPath, "/ui/config/frontend_lights/frontend_lights.gas",
            "frontend_lights.gas")
            ?? throw new FileNotFoundException("frontend_lights.gas missing from Logic.ds2res");
        var lights = Ds2FrontendLights.Load(lightsBytes);
        var configBytes = LoadGas(loadLogicPath, "/world/contentdb/templates/ui/ui.gas", "ui.gas")
            ?? throw new FileNotFoundException("ui.gas missing from Logic.ds2res");
        var config = Ds2FrontendSceneConfig.Load(configBytes);

        AddModel(config, lights, Ds2FrontendSceneConfig.BeachScene,
            Ds2FrontendSceneConfig.BeachScene, Matrix4x4.Identity, fire: false, requireAnim: false);
        AddModel(config, lights, Ds2FrontendSceneConfig.Placards,
            Ds2FrontendSceneConfig.Placards, YUpToZUp, fire: false, requireAnim: true);
        AddModel(config, lights, Ds2FrontendSceneConfig.Banner1,
            Ds2FrontendSceneConfig.Banner1, YUpToZUp, fire: false, requireAnim: true);
        AddModel(config, lights, Ds2FrontendSceneConfig.Banner2,
            Ds2FrontendSceneConfig.Banner2, YUpToZUp, fire: false, requireAnim: true);
        AddModel(config, lights, Ds2FrontendSceneConfig.FirePlacard,
            Ds2FrontendSceneConfig.Placards, YUpToZUp, fire: true, requireAnim: false);
        log($"[ds2-menu-3d] templates: beach+placards+banner1+banner2+fire; " +
            $"lights from frontend_lights.gas");
    }

    byte[]? LoadGas(Func<string, byte[]?>? loadLogicPath, string path, string basename)
    {
        var bytes = loadLogicPath?.Invoke(path);
        if (bytes is { Length: > 0 }) return bytes;
        return _resolver.TryLoadByBasename(basename, out var fallback) ? fallback : null;
    }

    void AddModel(Ds2FrontendSceneConfig config, Ds2FrontendLights lights,
        string templateName, string lightKey, Matrix4x4 transform, bool fire, bool requireAnim)
    {
        var tpl = config.Get(templateName)
            ?? throw new InvalidDataException($"ui.gas template '{templateName}' missing");
        if (!_resolver.TryLoadModel(tpl.Model, out var aspBytes))
            throw new FileNotFoundException($"frontend mesh '{tpl.Model}.asp' missing");
        var asp = AspMesh.Load(aspBytes);
        var lightSet = lights.Get(lightKey)
            ?? throw new InvalidDataException($"frontend_lights '{lightKey}' missing");

        Ds2Menu3DStaticMesh? staticGpu = null;
        SkinnedMesh? skinnedGpu = null;
        PrsAnimation? anim = null;
        var skin = Array.Empty<Matrix4x4>();
        if (asp.HasSkin && asp.BoneCount > 0)
        {
            if (asp.BoneCount > SkinnedMesh.MaxBones)
                throw new InvalidDataException($"{tpl.Model} has {asp.BoneCount} bones");
            skinnedGpu = new SkinnedMesh(_gl, asp);
            skin = new Matrix4x4[asp.BoneCount];
            Array.Fill(skin, Matrix4x4.Identity);
            var animName = tpl.AnimFiles.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(animName))
            {
                if (!_resolver.TryLoadByBasename(animName + ".prs", out var prsBytes))
                {
                    if (requireAnim)
                        throw new FileNotFoundException($"frontend clip '{animName}.prs' missing");
                }
                else anim = PrsAnimation.Load(prsBytes);
            }
            else if (requireAnim)
                throw new InvalidDataException($"ui.gas template '{templateName}' has no clip");
        }
        else
            staticGpu = new Ds2Menu3DStaticMesh(_gl, asp);

        var textures = new GlTexture?[asp.TextureNames.Count];
        if (fire) LoadFireFrames(tpl);
        else for (int i = 0; i < asp.TextureNames.Count; i++)
            textures[i] = LoadTexture(asp.TextureNames[i], _textures, required: true);

        _lightCount += lightSet.Lights.Count;
        _models.Add(new Ds2Menu3DModel
        {
            TemplateName = templateName, Asp = asp, Transform = transform,
            Lights = lightSet, StaticGpu = staticGpu, SkinnedGpu = skinnedGpu,
            Anim = anim, Skin = skin, Textures = textures, Fire = fire,
        });
    }

    void LoadFireFrames(Ds2FrontendSceneTemplate tpl)
    {
        var tsdName = tpl.TextureOverride0 ?? "b_gui_fe_mn_fire_01";
        if (!_resolver.TryLoadByBasename(tsdName + ".gas", out var tsdBytes))
            throw new FileNotFoundException($"fire frame TSD '{tsdName}.gas' missing");
        var frames = Ds2FrontendTextureFrames.Parse(GasDocument.DecodeText(tsdBytes), tsdName)
            ?? throw new InvalidDataException($"fire frame TSD '{tsdName}' unparsed");
        if (frames.Textures.Count == 0)
            throw new InvalidDataException($"fire frame TSD '{tsdName}' has no textures");
        _fireFrames = frames;
        foreach (var name in frames.Textures) LoadTexture(name, _fireTextures, required: true);
    }

    GlTexture? LoadTexture(string name, Dictionary<string, GlTexture> cache, bool required)
    {
        if (cache.TryGetValue(name, out var existing)) return existing;
        if (!_resolver.TryLoadByBasename(name + ".dds", out var bytes)
            && !_resolver.TryLoadByBasename(name + ".raw", out bytes))
        {
            if (required) throw new FileNotFoundException($"frontend texture '{name}' missing");
            return null;
        }
        var tex = new GlTexture(_gl, RawImage.Load(bytes));
        cache[name] = tex;
        return tex;
    }
}
