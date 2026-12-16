using System.Buffers.Binary;
using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class DdsResolverTests
{
    static byte[] RedDxt1()
    {
        var b = new byte[136];
        b[0] = (byte)'D'; b[1] = (byte)'D'; b[2] = (byte)'S'; b[3] = (byte)' ';
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(4), 124);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(12), 4);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(16), 4);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(76), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(80), 4);
        Encoding.ASCII.GetBytes("DXT1", b.AsSpan(84, 4));
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(128), 0xF800);
        return b;
    }

    [Fact]
    public void RawLookupFallsBackToDdsTexture()
    {
        var dds = RedDxt1();
        var writer = new TankWriter();
        writer.Add("/art/bitmaps/ds2_only.dds", dds);

        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-dds-{Guid.NewGuid():N}.ds2res");
        try
        {
            writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            using var tank = TankFile.Open(tmp);
            var resolver = new AssetResolver();
            resolver.Add(new TankReader(tank), "Objects.ds2res");

            Assert.True(resolver.TryLoadByBasename("ds2_only.raw", out var bytes));
            Assert.Equal(dds, bytes);
            var raw = RawImage.Load(bytes);
            Assert.Equal((4, 4), (raw.Width, raw.Height));
            Assert.False(resolver.TryLoadByBasename("missing.raw", out _));
        }
        finally
        {
            File.Delete(tmp);
        }
    }
}
