using System.Numerics;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

/// <summary>DS2 PRS v4/v5: same split RKEY/KLST key layout as v3, but chunk
/// versions follow the animation version, root keys may be absent, and the
/// INFO chunk's last string may end at EOF without a trailing NUL.</summary>
public class PrsDs2Tests
{
    static byte[] BuildPrs(uint version, string[] bones, Action<BinaryWriter> chunks, bool infoNullTerminated)
    {
        var names = new MemoryStream();
        foreach (var bone in bones)
        {
            names.Write(Encoding.ASCII.GetBytes(bone));
            names.WriteByte(0);
            while (names.Length % 4 != 0) names.WriteByte(0);
        }
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(0x4D494E41u); // ANIM
        w.Write(version);
        w.Write((uint)names.Length);
        w.Write((uint)bones.Length);
        w.Write(1.5f); // anim length
        for (int i = 0; i < 3; i++) w.Write(0f); // root travel
        for (int i = 0; i < 9; i++) w.Write(0f); // unkrot1/2 + float
        w.Write(names.ToArray());
        chunks(w);
        w.Write(0x444E4541u); // AEND
        w.Write(0x4F464E49u); // INFO
        w.Write(1u);
        w.Write(Encoding.ASCII.GetBytes("SiegeMax"));
        if (infoNullTerminated) w.Write((byte)0);
        return ms.ToArray();
    }

    static void WriteKlst(BinaryWriter w, uint version, uint boneIdx,
                          (float T, Quaternion Q)[] rots, (float T, Vector3 P)[] pos)
    {
        w.Write(0x54534C4Bu); // KLST
        w.Write(version);
        w.Write(boneIdx);
        w.Write(0u); // text offset (unused; names already read)
        w.Write((uint)rots.Length);
        w.Write((uint)pos.Length);
        foreach (var (t, q) in rots)
        {
            w.Write(t); w.Write(q.X); w.Write(q.Y); w.Write(q.Z); w.Write(q.W);
        }
        foreach (var (t, p) in pos)
        {
            w.Write(t); w.Write(p.X); w.Write(p.Y); w.Write(p.Z);
        }
    }

    static void WriteNote(BinaryWriter w, uint version, (float T, string Token)[] notes)
    {
        w.Write(0x45544F4Eu); // NOTE
        w.Write(version);
        w.Write((uint)notes.Length);
        foreach (var (t, token) in notes)
        {
            w.Write(t);
            w.Write(Encoding.ASCII.GetBytes(token));
        }
    }

    [Fact]
    public void LoadsV4SplitKeyListsAndTerminatedInfo()
    {
        var qz = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
        var data = BuildPrs(4u, new[] { "Root", "Bone01" }, w =>
        {
            WriteNote(w, 4u, new[] { (0f, "BEGL") });
            WriteKlst(w, 4u, 0u,
                new[] { (0f, Quaternion.Identity), (1f, qz) },
                new[] { (0f, Vector3.Zero), (1f, new Vector3(1f, 2f, 3f)) });
            WriteKlst(w, 4u, 1u,
                new[] { (0f, Quaternion.Identity) },
                new[] { (0f, new Vector3(0f, 0f, 1f)) });
        }, infoNullTerminated: true);

        var prs = PrsAnimation.Load(data);

        Assert.Equal(4u, prs.AnimVersion);
        Assert.Equal(2, prs.NumBones);
        Assert.Equal(new[] { "Root", "Bone01" }, prs.BoneNames);
        Assert.Null(prs.RootKeys);
        Assert.Equal(2, prs.BoneKeys[0]!.RotKeys.Count);
        Assert.Equal(2, prs.BoneKeys[0]!.PosKeys.Count);
        Assert.Equal(qz, prs.BoneKeys[0]!.RotKeys[1].Rotation);
        Assert.Equal(new Vector3(1f, 2f, 3f), prs.BoneKeys[0]!.PosKeys[1].Position);
        Assert.Single(prs.BoneKeys[1]!.RotKeys);
        Assert.Single(prs.BoneKeys[1]!.PosKeys);
        Assert.Equal("BEGL", Encoding.ASCII.GetString(BitConverter.GetBytes(prs.Notes[0].Token)));
        Assert.Equal(new[] { "SiegeMax" }, prs.InfoStrings);
    }

    [Fact]
    public void LoadsV5TrailingTracerAndUnterminatedInfoAtEof()
    {
        var qx = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2f);
        var data = BuildPrs(5u, new[] { "Pelvis" }, w =>
        {
            WriteNote(w, 5u, new[] { (0.5f, "BSWG"), (1f, "FIRE") });
            w.Write(0x52435254u); // TRCR
            w.Write(5u);
            w.Write(1u); // one tracer
            for (int i = 0; i < 6; i++) w.Write(0x3F000000u); // 24-byte opaque payload
            WriteKlst(w, 5u, 0u,
                new[] { (0f, Quaternion.Identity), (1f, qx) },
                new[] { (0f, new Vector3(0f, 0f, 2f)) });
        }, infoNullTerminated: false);

        var prs = PrsAnimation.Load(data);

        Assert.Equal(5u, prs.AnimVersion);
        Assert.Equal(1, prs.NumBones);
        Assert.Equal(1, prs.TracerCount);
        Assert.Equal(2, prs.Notes.Count);
        Assert.Equal("BSWG", Encoding.ASCII.GetString(BitConverter.GetBytes(prs.Notes[0].Token)));
        Assert.Equal("FIRE", Encoding.ASCII.GetString(BitConverter.GetBytes(prs.Notes[1].Token)));
        Assert.Equal(2, prs.BoneKeys[0]!.RotKeys.Count);
        Assert.Single(prs.BoneKeys[0]!.PosKeys);
        Assert.Equal(new Vector3(0f, 0f, 2f), prs.BoneKeys[0]!.PosKeys[0].Position);
        Assert.Equal(new[] { "SiegeMax" }, prs.InfoStrings);
    }

    [Fact]
    public void RejectsUnknownAnimationVersion()
    {
        var data = BuildPrs(6u, new[] { "Root" }, _ => { }, infoNullTerminated: true);
        var ex = Assert.Throws<NotSupportedException>(() => PrsAnimation.Load(data));
        Assert.Contains("0x6", ex.Message);
    }
}
