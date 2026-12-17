using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2Menu3DScene
{
    float _time;
    // Z-up authored camera: on the sand side looking across the shore at the
    // dragonpod, sky card, placards, banners and fire placard.
    static readonly Vector3 CameraPosition = new(14f, 6f, 2.0f);
    static readonly Vector3 CameraTarget = new(-18f, -8f, 1.0f);
    const float CameraFov = 50f * MathF.PI / 180f;

    public void Draw(int viewportW, int viewportH, float dt)
    {
        if (_disposed || viewportW <= 0 || viewportH <= 0 || _models.Count == 0) return;
        _time += MathF.Max(0f, dt);
        var gl = _gl;
        gl.Viewport(0, 0, (uint)viewportW, (uint)viewportH);
        gl.ClearColor(0.015f, 0.008f, 0.008f, 1f);
        gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        gl.Enable(EnableCap.DepthTest);
        gl.DepthFunc(DepthFunction.Lequal);
        gl.DepthMask(true);
        gl.Disable(EnableCap.CullFace);
        gl.Disable(EnableCap.Blend);

        float aspect = (float)viewportW / viewportH;
        var viewProj = Matrix4x4.CreateLookAt(CameraPosition, CameraTarget, Vector3.UnitZ)
                     * Matrix4x4.CreatePerspectiveFieldOfView(CameraFov, aspect, 0.1f, 400f);
        _shader.Use();
        _shader.SetMatrix4("uViewProj", viewProj);
        _shader.SetInt("uAlbedo", 0);

        foreach (var m in _models)
            if (!m.Fire) DrawModel(m);

        bool firePass = false;
        foreach (var m in _models)
        {
            if (!m.Fire) continue;
            if (!firePass)
            {
                firePass = true;
                gl.Enable(EnableCap.Blend);
                gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                gl.DepthMask(false);
            }
            DrawModel(m);
        }
        if (firePass)
        {
            gl.DepthMask(true);
            gl.Disable(EnableCap.Blend);
        }
        gl.DepthFunc(DepthFunction.Less);
        gl.Enable(EnableCap.CullFace);
    }

    void DrawModel(Ds2Menu3DModel m)
    {
        _shader.SetMatrix4("uModel", m.Transform);
        _shader.SetInt("uSkinned", m.IsSkinned ? 1 : 0);
        if (m.IsSkinned && m.Anim is not null)
        {
            float len = m.Anim.AnimLength;
            float t = len > 0f ? _time % len : _time;
            AnimationRuntime.ComputeSkinMatrices(m.Asp, m.Anim, t, m.Skin);
        }
        if (m.IsSkinned) _shader.SetMatrix4Array("uBones[0]", m.Skin);

        ApplyLighting(m);
        _shader.SetVec4("uTint", 1f, 1f, 1f, 1f);
        _shader.SetInt("uUnlit", m.Fire ? 1 : 0);
        _shader.SetFloat("uAlphaCutoff", m.Fire ? 0.01f : 0.5f);

        int lastTex = -2;
        if (m.Fire)
        {
            var frameName = _fireFrames?.TextureAt(_time);
            GlTexture? fireTex = null;
            if (frameName is not null) _fireTextures.TryGetValue(frameName, out fireTex);
            BindTexture(fireTex);
            lastTex = 0;
        }
        var subsets = m.Asp.Subsets;
        for (int i = 0; i < subsets.Length; i++)
        {
            var sub = subsets[i];
            if (!m.Fire && sub.TextureIndex != lastTex)
            {
                lastTex = sub.TextureIndex;
                var tex = sub.TextureIndex >= 0 && sub.TextureIndex < m.Textures.Length
                    ? m.Textures[sub.TextureIndex] : null;
                BindTexture(tex);
            }
            if (m.IsSkinned) m.SkinnedGpu!.DrawSubset(sub.FirstTriangle, sub.TriangleCount);
            else m.StaticGpu!.DrawSubset(sub.FirstTriangle, sub.TriangleCount);
        }
    }

    void BindTexture(GlTexture? tex)
    {
        if (tex is not null)
        {
            tex.Bind(TextureUnit.Texture0);
            _shader.SetInt("uHasTexture", 1);
        }
        else _shader.SetInt("uHasTexture", 0);
    }
}
