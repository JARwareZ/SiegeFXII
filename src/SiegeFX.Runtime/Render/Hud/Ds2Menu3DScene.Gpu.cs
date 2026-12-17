using System.Numerics;
using Silk.NET.OpenGL;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

/// <summary>
/// Static subsetted GL mesh for the DS2 frontend 3D scene. Mirrors
/// <see cref="SkinnedMesh"/>'s per-corner layout but without skin attributes, so
/// multi-subset meshes like the beach scene can bind one texture per BSMM span.
/// </summary>
internal sealed class Ds2Menu3DStaticMesh : IDisposable
{
    readonly GL _gl;
    readonly uint _vao;
    readonly uint _vbo;
    readonly uint _ebo;
    readonly int _indexCount;

    public Ds2Menu3DStaticMesh(GL gl, AspMesh mesh)
    {
        _gl = gl;
        var data = new float[mesh.Corners.Length * 8];
        for (int i = 0; i < mesh.Corners.Length; i++)
        {
            var c = mesh.Corners[i];
            var p = mesh.Positions[c.VertexIndex];
            int o = i * 8;
            data[o + 0] = p.X; data[o + 1] = p.Y; data[o + 2] = p.Z;
            data[o + 3] = c.Normal.X; data[o + 4] = c.Normal.Y; data[o + 5] = c.Normal.Z;
            data[o + 6] = c.Uv.X; data[o + 7] = c.Uv.Y;
        }
        var indices = new uint[mesh.TriangleIndices.Length];
        for (int i = 0; i < indices.Length; i++) indices[i] = (uint)mesh.TriangleIndices[i];
        _indexCount = indices.Length;

        _vao = _gl.GenVertexArray();
        _vbo = _gl.GenBuffer();
        _ebo = _gl.GenBuffer();
        _gl.BindVertexArray(_vao);
        _gl.BindBuffer(GLEnum.ArrayBuffer, _vbo);
        unsafe
        {
            fixed (float* p = data)
                _gl.BufferData(GLEnum.ArrayBuffer, (nuint)(data.Length * sizeof(float)),
                    p, GLEnum.StaticDraw);
            _gl.EnableVertexAttribArray(0);
            _gl.VertexAttribPointer(0, 3, GLEnum.Float, false, 8 * sizeof(float), (void*)0);
            _gl.EnableVertexAttribArray(1);
            _gl.VertexAttribPointer(1, 3, GLEnum.Float, false, 8 * sizeof(float),
                (void*)(3 * sizeof(float)));
            _gl.EnableVertexAttribArray(2);
            _gl.VertexAttribPointer(2, 2, GLEnum.Float, false, 8 * sizeof(float),
                (void*)(6 * sizeof(float)));
        }
        _gl.BindBuffer(GLEnum.ElementArrayBuffer, _ebo);
        unsafe
        {
            fixed (uint* p = indices)
                _gl.BufferData(GLEnum.ElementArrayBuffer, (nuint)(indices.Length * sizeof(uint)),
                    p, GLEnum.StaticDraw);
        }
        _gl.BindVertexArray(0);
        _gl.BindBuffer(GLEnum.ArrayBuffer, 0);
        _gl.BindBuffer(GLEnum.ElementArrayBuffer, 0);
    }

    public void DrawSubset(int firstTriangle, int triangleCount)
    {
        if (triangleCount <= 0) return;
        _gl.BindVertexArray(_vao);
        unsafe
        {
            var offset = (nint)(firstTriangle * 3 * sizeof(uint));
            _gl.DrawElements(GLEnum.Triangles, (uint)(triangleCount * 3),
                GLEnum.UnsignedInt, (void*)offset);
        }
        _gl.BindVertexArray(0);
    }

    public void Dispose()
    {
        _gl.DeleteBuffer(_vbo);
        _gl.DeleteBuffer(_ebo);
        _gl.DeleteVertexArray(_vao);
    }
}
