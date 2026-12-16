using System.Numerics;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class PrsTracerTests
{
    const float Rate = PrsTracer.SampleRateHz;
    static byte[] BuildPrs(uint version, int numBones, Action<BinaryWriter> writeChunks)
    {
        var names = new MemoryStream();
        for (var i = 0; i < numBones; i++)
        {
            var name = $"Bone{i:D2}";
            names.Write(Encoding.ASCII.GetBytes(name));
            names.WriteByte(0);
            while (names.Length % 4 != 0) names.WriteByte(0);
        }
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(0x4D494E41u); // ANIM
        w.Write(version);
        w.Write((uint)names.Length);
        w.Write((uint)numBones);
        w.Write(1.5f);
        for (var i = 0; i < 12; i++) w.Write(0f);
        w.Write(names.ToArray());
        writeChunks(w);
        w.Write(0x444E4541u); // AEND
        w.Write(0x4F464E49u); // INFO
        w.Write(0u);
        return ms.ToArray();
    }
    static void WriteV5Block(BinaryWriter w, float start, float end, float[][] rotations, Vector3[] positions)
    {
        var n = positions.Length;
        var header = new byte[48];
        BitConverter.GetBytes(start).CopyTo(header, 4);
        BitConverter.GetBytes(end).CopyTo(header, 8);
        BitConverter.GetBytes((uint)n).CopyTo(header, 44);
        w.Write(header);
        foreach (var r in rotations) foreach (var f in r) w.Write(f);
        foreach (var p in positions) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
    }
    static float[] Identity => new float[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 };
    static float[] RotZ90 => new float[] { 0, 1, 0, -1, 0, 0, 0, 0, 1 };
    static void WriteV3Tracer(BinaryWriter w, float start, float end, float[][] rotations, Vector3[] positions)
    {
        w.Write(0x52435254u); // TRCR
        w.Write(3u);
        w.Write((uint)positions.Length);
        w.Write(start);
        w.Write(end);
        foreach (var r in rotations) foreach (var f in r) w.Write(f);
        foreach (var p in positions) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
    }
    [Fact]
    public void ParsesV5TracerHeaderSamplesAndRotationMatrix()
    {
        var start = 0.5f;
        var end = start + 1f / Rate;
        var data = BuildPrs(5u, 1, w =>
        {
            w.Write(0x52435254u); // TRCR
            w.Write(5u);
            w.Write(1u);
            WriteV5Block(w, start, end, new[] { Identity, RotZ90 },
                new[] { new Vector3(1, 2, 3), new Vector3(4, 5, 6) });
        });
        var prs = PrsAnimation.Load(data);
        Assert.Equal(1, prs.TracerCount);
        var tracer = Assert.Single(prs.Tracers);
        Assert.Equal(start, tracer.StartTime);
        Assert.Equal(end, tracer.EndTime);
        Assert.Equal(2, tracer.SampleCount);
        Assert.Equal(start + 1f / Rate, tracer.SampleTime(1));
        Assert.Equal(Vector3.One, new Vector3(tracer.Samples[0].Rotation.M11, tracer.Samples[0].Rotation.M22, tracer.Samples[0].Rotation.M33));
        Assert.Equal(new Vector3(1, 2, 3), tracer.Samples[0].Position);
        var r = tracer.Samples[1].Rotation;
        Assert.Equal(0f, r.M11);
        Assert.Equal(1f, r.M12);
        Assert.Equal(-1f, r.M21);
        Assert.Equal(1f, r.M44);
        Assert.Equal(new Vector3(4, 5, 6), tracer.Samples[1].Position);
    }
    [Fact]
    public void ParsesV5MultipleTracerBlocks()
    {
        var start1 = 0.25f;
        var start2 = 0.75f;
        var data = BuildPrs(5u, 2, w =>
        {
            w.Write(0x52435254u); // TRCR
            w.Write(5u);
            w.Write(2u);
            WriteV5Block(w, start1, start1 + 1f / Rate, new[] { Identity, Identity },
                new[] { new Vector3(1, 0, 0), new Vector3(2, 0, 0) });
            WriteV5Block(w, start2, start2, new[] { Identity }, new[] { new Vector3(9, 8, 7) });
        });
        var prs = PrsAnimation.Load(data);
        Assert.Equal(2, prs.TracerCount);
        Assert.Equal(2, prs.Tracers.Count);
        Assert.Equal(2, prs.Tracers[0].SampleCount);
        Assert.Equal(1, prs.Tracers[1].SampleCount);
        Assert.Equal(start2, prs.Tracers[1].StartTime);
        Assert.Equal(new Vector3(9, 8, 7), prs.Tracers[1].Samples[0].Position);
    }
    [Fact]
    public void ParsesV3SingleTracerWithSampleCountInChunkHeader()
    {
        var start = 0.25f;
        var end = start + 1f / Rate;
        var data = BuildPrs(3u, 1, w =>
            WriteV3Tracer(w, start, end, new[] { Identity, RotZ90 },
                new[] { new Vector3(0, 0, 1), new Vector3(0, 0, 2) }));
        var prs = PrsAnimation.Load(data);

        Assert.Equal(1, prs.TracerCount);
        var tracer = Assert.Single(prs.Tracers);
        Assert.Equal(start, tracer.StartTime);
        Assert.Equal(end, tracer.EndTime);
        Assert.Equal(2, tracer.SampleCount);
        Assert.Equal(new Vector3(0, 0, 2), tracer.Samples[1].Position);
        Assert.Equal(1f, tracer.Samples[1].Rotation.M12);
        Assert.Equal(-1f, tracer.Samples[1].Rotation.M21);
    }

    [Fact]
    public void InvalidTracerPayloadFallsBackToResync()
    {
        var start = 0.5f;
        var end = start + 1f / Rate;
        var badRotation = new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        var data = BuildPrs(5u, 1, w =>
        {
            w.Write(0x52435254u); // TRCR
            w.Write(5u);
            w.Write(1u);
            WriteV5Block(w, start, end, new[] { Identity, badRotation },
                new[] { new Vector3(1, 2, 3), new Vector3(4, 5, 6) });
        });

        var prs = PrsAnimation.Load(data);

        Assert.Equal(1, prs.TracerCount);
        Assert.Empty(prs.Tracers);
    }
}
