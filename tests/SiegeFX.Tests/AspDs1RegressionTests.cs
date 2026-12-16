using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class AspDs1RegressionTests
{
    static byte[] Chunk(string id, Action<BinaryWriter> body, byte major, byte minor)
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes(id));
        w.Write((uint)(major | (minor << 8)));
        body(w);
        return ms.ToArray();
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

    static byte[] Concat(params byte[][] parts) => parts.SelectMany(p => p).ToArray();

    [Fact]
    public void KeepsBcRnCornersAndOneBasedBonesForDs1V23()
    {
        const byte maj = 2, min = 3;
        var text = Text("tex", "bone");
        var data = Concat(
            Chunk("BMSH", w => {
                w.Write((uint)text.Length); w.Write(1u); w.Write(1u);
                w.Write(2u); w.Write(1u); w.Write(1u);
                w.Write(text);
            }, maj, min),
            Chunk("BONH", w => {
                w.Write(0u); w.Write(uint.MaxValue); w.Write(28u);
            }, maj, min),
            Chunk("BSMM", w => {
                w.Write(1u); w.Write(0u); w.Write(1u);
            }, maj, min),
            Chunk("BVTX", w => {
                w.Write(2u);
                w.Write(0f); w.Write(0f); w.Write(0f);
                w.Write(1f); w.Write(0f); w.Write(0f);
            }, maj, min),
            Chunk("BCRN", w => {
                w.Write(3u);
                for (var i = 0; i < 3; i++)
                {
                    w.Write(i == 1 ? 1u : 0u);
                    w.Write(0f); w.Write(0f); w.Write(1f - i * 0.5f);
                    w.Write(0x01020304u + (uint)i);
                    w.Write(0u);
                    w.Write(0.1f * i); w.Write(0.2f * i);
                }
            }, maj, min),
            Chunk("WCRN", w => {
                w.Write(3u);
                for (var i = 0; i < 3; i++)
                {
                    w.Write(0f); w.Write(0f); w.Write(0f);
                    w.Write(i == 0 ? 1f : 0f); w.Write(0f); w.Write(0f); w.Write(0f);
                    w.Write((byte)1); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                    w.Write(9f); w.Write(9f); w.Write(9f);
                    w.Write(0xFFFFFFFFu);
                    w.Write(9f); w.Write(9f);
                }
            }, maj, min),
            Chunk("BTRI", w => {
                w.Write(1u); w.Write(0u); w.Write(3u);
                w.Write(0u); w.Write(1u); w.Write(2u);
            }, maj, min));

        var mesh = AspMesh.Load(data);

        Assert.Equal((2, 3), (mesh.AspVersionMajor, mesh.AspVersionMinor));
        Assert.Equal(new[] { 0, 1, 0 }, mesh.Corners.Select(c => c.VertexIndex).ToArray());
        // BCRN stays authoritative for normal/color/UV even when WCRN carries data.
        Assert.Equal(new System.Numerics.Vector3(0f, 0f, 1f), mesh.Corners[0].Normal);
        Assert.Equal(0x01020304u, mesh.Corners[0].Color);
        Assert.Equal(new System.Numerics.Vector2(0f, 0f), mesh.Corners[0].Uv);
        Assert.Equal(new[] { 0, 1, 2 }, mesh.TriangleIndices);
        Assert.True(mesh.HasSkin);
        // v2.x WCRN bone index 1 means BoneNames[0] (1-based on disk).
        Assert.Equal(1f, mesh.SkinWeights[0].X);
        Assert.Equal(0u, mesh.SkinBones[0] & 0xFF);
    }
}
