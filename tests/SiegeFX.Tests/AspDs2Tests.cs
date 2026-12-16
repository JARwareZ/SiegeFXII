using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class AspDs2Tests
{
    static byte[] Chunk(string id, Action<BinaryWriter> body, byte major = 5, byte minor = 0)
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes(id));
        w.Write((uint)(major | (minor << 8)));
        body(w);
        return ms.ToArray();
    }

    static void U32s(BinaryWriter w, params uint[] vals)
    {
        foreach (var v in vals) w.Write(v);
    }

    static byte[] Text(params string[] names)
    {
        var ms = new MemoryStream();
        foreach (var name in names)
        {
            ms.Write(Encoding.ASCII.GetBytes(name));
            ms.WriteByte(0);
            while (ms.Length % 4 != 0) ms.WriteByte(0);
        }
        return ms.ToArray();
    }

    static byte[] Bmsh(int numBones, int numTextures, int numVerts, int numSubMeshes, params string[] names)
    {
        var text = Text(names);
        return Chunk("BMSH", w => {
            U32s(w, (uint)text.Length, (uint)numBones, (uint)numTextures,
                (uint)numVerts, (uint)numSubMeshes, 1u);
            w.Write(text);
        });
    }

    static byte[] Bonh(params int[] parents) =>
        Chunk("BONH", w => {
            for (var i = 0; i < parents.Length; i++)
            {
                U32s(w, (uint)i, parents[i] < 0 ? uint.MaxValue : (uint)parents[i], 28u);
            }
        });

    static byte[] Bsmm(params (uint Tex, uint Span)[] recs) =>
        Chunk("BSMM", w => {
            w.Write((uint)recs.Length);
            foreach (var (tex, span) in recs) U32s(w, tex, span);
        });

    static byte[] Bvtx(params (float X, float Y, float Z)[] verts) =>
        Chunk("BVTX", w => {
            w.Write((uint)verts.Length);
            foreach (var (x, y, z) in verts) { w.Write(x); w.Write(y); w.Write(z); }
        });

    static byte[] Wcrn(params (float W, int Bone, float Nx, float Ny, float Nz, uint Color, float U, float V)[] recs) =>
        Chunk("WCRN", w => {
            w.Write((uint)recs.Length);
            foreach (var r in recs)
            {
                w.Write(0f); w.Write(0f); w.Write(0f); // pos ignored: BVMP names the vertex
                w.Write(r.W); w.Write(0f); w.Write(0f); w.Write(0f);
                w.Write((byte)r.Bone); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                w.Write(r.Nx); w.Write(r.Ny); w.Write(r.Nz);
                w.Write(r.Color);
                w.Write(r.U); w.Write(r.V);
            }
        });

    static byte[] Bvmp(params int[][] cornersByVertex) =>
        Chunk("BVMP", w => {
            foreach (var corners in cornersByVertex)
            {
                w.Write((uint)corners.Length);
                foreach (var c in corners) w.Write((uint)c);
            }
        });

    static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    [Fact]
    public void LoadsDs2V5MeshFromWcrnAndBvmp()
    {
        var data = Concat(
            Bmsh(2, 1, 3, 1, "tex", "root", "bone1"),
            Bonh(-1, 0),
            Bsmm((0, 1)),
            Bvtx((0f, 0f, 0f), (1f, 0f, 0f), (0f, 1f, 0f)),
            Wcrn(
                (1f, 1, 0f, 0f, 1f, 0x11223344u, 0.25f, 0.75f),
                (0.5f, 0, 1f, 0f, 0f, 0xAABBCCDDu, 0.1f, 0.2f),
                (0f, 0, 0f, 1f, 0f, 0xFFFFFFFFu, 0.3f, 0.4f)),
            Bvmp(new[] { 1 }, new[] { 2 }, new[] { 0 }),
            Chunk("BTRI", w => {
                U32s(w, 1u, 0u, 3u);
                U32s(w, 0u, 1u, 2u);
            }));

        var mesh = AspMesh.Load(data);

        Assert.Equal((5, 0), (mesh.AspVersionMajor, mesh.AspVersionMinor));
        Assert.Equal("tex", mesh.MeshName);
        Assert.Equal(3, mesh.Positions.Length);
        Assert.Equal(3, mesh.Corners.Length);
        // BVMP names each corner's vertex; WCRN's own position field is ignored.
        Assert.Equal(new[] { 2, 0, 1 }, mesh.Corners.Select(c => c.VertexIndex).ToArray());
        Assert.Equal(new System.Numerics.Vector3(0f, 0f, 1f), mesh.Corners[0].Normal);
        Assert.Equal(0x11223344u, mesh.Corners[0].Color);
        Assert.Equal(new System.Numerics.Vector2(0.25f, 0.75f), mesh.Corners[0].Uv);
        Assert.Equal(new[] { 0, 1, 2 }, mesh.TriangleIndices);
        Assert.Equal(new AspMesh.Subset(0, 1, 0), Assert.Single(mesh.Subsets));
        Assert.Equal(new[] { -1, 0 }, mesh.BoneParents);
        Assert.True(mesh.HasSkin);
        Assert.Equal(1f, mesh.SkinWeights[0].X);
        Assert.Equal(1u, mesh.SkinBones[0] & 0xFF); // v5.0 bone indices are 0-based
        Assert.Equal(0.5f, mesh.SkinWeights[1].X);
        Assert.Equal(0u, mesh.SkinBones[1] & 0xFF);
    }

    [Fact]
    public void AcceptsDs2EmptySubmeshSlot()
    {
        var data = Concat(
            Bmsh(1, 1, 0, 1, "tex", "root"),
            Bonh(-1),
            Bsmm(),
            Bvtx(),
            Wcrn(),
            Bvmp(),
            Chunk("BTRI", w => w.Write(0u)));

        var mesh = AspMesh.Load(data);

        Assert.Empty(mesh.Positions);
        Assert.Empty(mesh.Corners);
        Assert.Equal(0, mesh.TriangleCount);
        Assert.Empty(mesh.Subsets);
        Assert.False(mesh.HasSkin);
        Assert.Equal(new[] { -1 }, mesh.BoneParents);
    }

    static byte[] MeshWithCorruptFace(params int[][] faces)
    {
        var bsmm = faces.Length == 3
            ? Bsmm((0, 3))
            : Bsmm((0, 2), (1, 2));
        var btri = Chunk("BTRI", w => {
            w.Write((uint)faces.Length);
            if (faces.Length == 3) U32s(w, 0u, 3u);
            else U32s(w, 0u, 2u, 0u, 2u);
            foreach (var face in faces) U32s(w, (uint)face[0], (uint)face[1], (uint)face[2]);
        });
        return Concat(
            Bmsh(0, 1, 3, 1, "tex"),
            bsmm,
            Bvtx((0f, 0f, 0f), (1f, 0f, 0f), (0f, 1f, 0f)),
            Wcrn((0f, 0, 0f, 0f, 1f, 0u, 0f, 0f), (0f, 0, 0f, 0f, 1f, 0u, 1f, 0f),
                 (0f, 0, 0f, 0f, 1f, 0u, 0f, 1f)),
            Bvmp(new[] { 0 }, new[] { 1 }, new[] { 2 }),
            btri);
    }

    [Fact]
    public void StrictModeRejectsCorruptBtriFaceAndTolerantModeSkipsIt()
    {
        var data = MeshWithCorruptFace([0, 1, 2], [0, 99, 2], [2, 1, 0]);

        var ex = Assert.Throws<InvalidDataException>(() => AspMesh.Load(data));
        Assert.Contains("BTRI index 99 at triangle 1 out of range (corners=3)", ex.Message);

        var mesh = AspMesh.Load(data, tolerateCorruptTriangles: true);
        Assert.Equal(new[] { 0, 1, 2, 2, 1, 0 }, mesh.TriangleIndices);
        Assert.Equal(new AspMesh.SkippedTriangle(1, 0, 99, 2), Assert.Single(mesh.SkippedTriangles));
        Assert.Equal(new AspMesh.Subset(0, 2, 0), Assert.Single(mesh.Subsets));
    }

    [Fact]
    public void TolerantModeRebuildsSubsetSpansAroundSkippedFace()
    {
        var mesh = AspMesh.Load(
            MeshWithCorruptFace([0, 1, 2], [1, 2, 0], [0, 500, 1], [2, 0, 1]),
            tolerateCorruptTriangles: true);

        Assert.Equal(3, mesh.TriangleCount);
        Assert.Equal(new AspMesh.SkippedTriangle(2, 0, 500, 1), Assert.Single(mesh.SkippedTriangles));
        Assert.Equal(new[] { new AspMesh.Subset(0, 2, 0), new AspMesh.Subset(2, 1, 1) }, mesh.Subsets);
    }
}
