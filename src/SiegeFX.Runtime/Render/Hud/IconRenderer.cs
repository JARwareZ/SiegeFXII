using System.Numerics;
using Silk.NET.OpenGL;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Textured-rect emitter for HUD icons (inventory cells, equipment slots,
/// minimap markers). Pairs with <see cref="BarRenderer"/> /
/// <see cref="TextRenderer"/> — same screen-down ortho space, same blend
/// pass — but samples an arbitrary <see cref="GlTexture"/> per draw.
///
/// V coordinates are flipped so DS1's bottom-up .raw textures (the
/// <c>b_gui_ig_*</c> icon set, all of which ship that way) render
/// right-side-up under the screen-down origin shader convention.
/// </summary>
public sealed class IconRenderer : IDisposable
{
    private readonly GL _gl;
    private readonly Shader _shader;
    private readonly uint _vao;
    private readonly uint _vbo;

    private const int FloatsPerVertex = 4; // x, y, u, v
    private const int VerticesPerQuad = 6;
    private readonly float[] _verts = new float[FloatsPerVertex * VerticesPerQuad];

    private const string VertexSource = @"#version 330 core
layout(location=0) in vec2 aPos;
layout(location=1) in vec2 aUv;
uniform vec2 uViewport;
out vec2 vUv;
void main() {
    float x =  (aPos.x / uViewport.x) * 2.0 - 1.0;
    float y =  1.0 - (aPos.y / uViewport.y) * 2.0;
    gl_Position = vec4(x, y, 0.0, 1.0);
    vUv = aUv;
}";

    private const string FragmentSource = @"#version 330 core
in vec2 vUv;
uniform sampler2D uTex;
uniform vec4 uTint;
out vec4 frag;
void main() {
    vec4 s = texture(uTex, vUv);
    if (s.a < 0.02) discard;
    frag = vec4(s.rgb * uTint.rgb, s.a * uTint.a);
}";

    public IconRenderer(GL gl)
    {
        _gl = gl;
        _shader = new Shader(_gl, VertexSource, FragmentSource);
        _vao = _gl.GenVertexArray();
        _vbo = _gl.GenBuffer();
        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        unsafe
        {
            _gl.VertexAttribPointer(0, 2, GLEnum.Float, false, FloatsPerVertex * sizeof(float), (void*)0);
            _gl.EnableVertexAttribArray(0);
            _gl.VertexAttribPointer(1, 2, GLEnum.Float, false, FloatsPerVertex * sizeof(float), (void*)(2 * sizeof(float)));
            _gl.EnableVertexAttribArray(1);
        }
        _gl.BindVertexArray(0);
    }

    /// <summary>Draw <paramref name="tex"/> stretched to fill the rect at
    /// (<paramref name="x"/>, <paramref name="y"/>). Tint multiplies the
    /// sample (RGBA 0..1); pass <c>(1,1,1,1)</c> for the unmodified icon.
    /// Caller must have an active blend pass — see
    /// <see cref="TextRenderer.BeginPass"/>.</summary>
    public void DrawIcon(int viewportW, int viewportH, GlTexture tex,
                         int x, int y, int w, int h, Vector4 tint)
        => DrawIcon(viewportW, viewportH, tex, x, y, w, h, tint, 0f, 0f, 1f, 1f);

    /// <summary>Phase 25-CHROME-FOLD10 — UV-cropped overload for blitting
    /// a SUB-REGION of an atlas texture. Useful for DS1's multi-element
    /// frontend atlases where a "button" widget actually means "crop to
    /// these UV coords of this 256x256 atlas." UV inputs are in VISUAL
    /// space (top-left = 0,0; bottom-right = 1,1) — the V flip for
    /// bottom-up RAW textures is handled internally.</summary>
    public void DrawIcon(int viewportW, int viewportH, GlTexture tex,
                         int x, int y, int w, int h, Vector4 tint,
                         float uMin, float vMin, float uMax, float vMax)
    {
        if (w <= 0 || h <= 0 || tint.W <= 0f) return;

        float px0 = x;
        float py0 = y;
        float px1 = x + w;
        float py1 = y + h;
        // V flip: visual top (vMin) maps to OpenGL V=1-vMin (top of stored
        // bottom-up image); visual bottom (vMax) maps to V=1-vMax. So at
        // the quad's top vertex we sample V=1-vMin, at the bottom V=1-vMax.
        float u0 = uMin, u1 = uMax;
        float v0 = 1f - vMin;
        float v1 = 1f - vMax;

        int wi = 0;
        void EmitVert(float px, float py, float uu, float vv)
        {
            _verts[wi++] = px;
            _verts[wi++] = py;
            _verts[wi++] = uu;
            _verts[wi++] = vv;
        }
        EmitVert(px0, py0, u0, v0);
        EmitVert(px0, py1, u0, v1);
        EmitVert(px1, py1, u1, v1);
        EmitVert(px0, py0, u0, v0);
        EmitVert(px1, py1, u1, v1);
        EmitVert(px1, py0, u1, v0);

        _shader.Use();
        _shader.SetVec4("uTint", tint.X, tint.Y, tint.Z, tint.W);
        var loc = _gl.GetUniformLocation(_shader.Handle, "uViewport");
        if (loc >= 0) _gl.Uniform2(loc, (float)viewportW, (float)viewportH);
        tex.Bind(TextureUnit.Texture0);
        _shader.SetInt("uTex", 0);

        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        unsafe
        {
            fixed (float* p = _verts)
                _gl.BufferData(GLEnum.ArrayBuffer, (nuint)(_verts.Length * sizeof(float)),
                    p, GLEnum.DynamicDraw);
        }
        _gl.DrawArrays(GLEnum.Triangles, 0, (uint)VerticesPerQuad);
        _gl.BindVertexArray(0);
    }

    /// <summary>Draw <paramref name="tex"/> centered at (cx,cy), rotated by
    /// <paramref name="angleRad"/> radians around its center (screen +Y down,
    /// positive angle turns clockwise). Full 0..1 visual UV square.</summary>
    public void DrawIconRotated(int viewportW, int viewportH, GlTexture tex,
                                float cx, float cy, int w, int h, float angleRad,
                                Vector4 tint)
    {
        if (w <= 0 || h <= 0 || tint.W <= 0f) return;
        float hw = w * 0.5f, hh = h * 0.5f;
        float c = MathF.Cos(angleRad), s = MathF.Sin(angleRad);
        int wi = 0;
        void Emit(float lx, float ly, float uu, float vv)
        {
            _verts[wi++] = cx + lx * c - ly * s;
            _verts[wi++] = cy + lx * s + ly * c;
            _verts[wi++] = uu;
            _verts[wi++] = vv;
        }
        void Quad()
        {
            Emit(-hw, -hh, 0f, 1f);
            Emit(-hw,  hh, 0f, 0f);
            Emit( hw,  hh, 1f, 0f);
            Emit(-hw, -hh, 0f, 1f);
            Emit( hw,  hh, 1f, 0f);
            Emit( hw, -hh, 1f, 1f);
        }
        Quad();
        _shader.Use();
        _shader.SetVec4("uTint", tint.X, tint.Y, tint.Z, tint.W);
        var loc = _gl.GetUniformLocation(_shader.Handle, "uViewport");
        if (loc >= 0) _gl.Uniform2(loc, (float)viewportW, (float)viewportH);
        tex.Bind(TextureUnit.Texture0);
        _shader.SetInt("uTex", 0);
        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        unsafe
        {
            fixed (float* p = _verts)
                _gl.BufferData(GLEnum.ArrayBuffer, (nuint)(_verts.Length * sizeof(float)),
                    p, GLEnum.DynamicDraw);
        }
        _gl.DrawArrays(GLEnum.Triangles, 0, (uint)VerticesPerQuad);
        _gl.BindVertexArray(0);
    }

    /// <summary>Draw a cropped sub-region rotated in-place inside the axis-aligned
    /// rect (DS2 rotate_angle semantics: the image rotates about its center and
    /// its rotated bounds fill the rect). UV inputs are visual top-down.</summary>
    public void DrawIconRotated(int viewportW, int viewportH, GlTexture tex,
                                int x, int y, int w, int h, float angleRad,
                                Vector4 tint, float uMin, float vMin,
                                float uMax, float vMax)
    {
        if (w <= 0 || h <= 0 || tint.W <= 0f) return;
        float c = MathF.Cos(angleRad), s = MathF.Sin(angleRad);
        float du = uMax - uMin, dv = vMax - vMin;
        void Uv(float px, float py, out float u, out float v)
        {
            float qx = c * px + s * py;
            float qy = -s * px + c * py;
            u = uMin + (qx + 0.5f) * du;
            v = vMin + (qy + 0.5f) * dv;
        }
        Uv(-0.5f, -0.5f, out float u0, out float v0);
        Uv(-0.5f,  0.5f, out float u1, out float v1);
        Uv( 0.5f,  0.5f, out float u2, out float v2);
        Uv( 0.5f, -0.5f, out float u3, out float v3);
        float px0 = x, py0 = y, px1 = x + w, py1 = y + h;
        int wi = 0;
        void Emit(float px, float py, float uu, float vv)
        {
            _verts[wi++] = px;
            _verts[wi++] = py;
            _verts[wi++] = uu;
            _verts[wi++] = 1f - vv;
        }
        Emit(px0, py0, u0, v0);
        Emit(px0, py1, u1, v1);
        Emit(px1, py1, u2, v2);
        Emit(px0, py0, u0, v0);
        Emit(px1, py1, u2, v2);
        Emit(px1, py0, u3, v3);
        _shader.Use();
        _shader.SetVec4("uTint", tint.X, tint.Y, tint.Z, tint.W);
        var loc = _gl.GetUniformLocation(_shader.Handle, "uViewport");
        if (loc >= 0) _gl.Uniform2(loc, (float)viewportW, (float)viewportH);
        tex.Bind(TextureUnit.Texture0);
        _shader.SetInt("uTex", 0);
        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        unsafe
        {
            fixed (float* p = _verts)
                _gl.BufferData(GLEnum.ArrayBuffer, (nuint)(_verts.Length * sizeof(float)),
                    p, GLEnum.DynamicDraw);
        }
        _gl.DrawArrays(GLEnum.Triangles, 0, (uint)VerticesPerQuad);
        _gl.BindVertexArray(0);
    }

    public void Dispose()
    {
        _shader.Dispose();
        _gl.DeleteBuffer(_vbo);
        _gl.DeleteVertexArray(_vao);
    }
}
