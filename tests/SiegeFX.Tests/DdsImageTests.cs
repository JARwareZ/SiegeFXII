using System.Buffers.Binary;
using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class DdsImageTests
{
    static byte[] Header(string fourcc = "DXT1", int width = 4, int height = 4, int mips = 0, int payload = 8)
    {
        var b = new byte[DdsImage.HeaderSize + payload];
        b[0] = (byte)'D'; b[1] = (byte)'D'; b[2] = (byte)'S'; b[3] = (byte)' ';
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(4), 124);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(12), height);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(16), width);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(28), (uint)mips);
        BinaryPrimitives.WriteInt32LittleEndian(b.AsSpan(76), 32);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(80), 4);
        Encoding.ASCII.GetBytes(fourcc, b.AsSpan(84, 4));
        return b;
    }

    static byte[] Dxt1(ushort c0, ushort c1, uint indices)
    {
        var b = Header(width: 4, height: 4, payload: 8);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(128), c0);
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(130), c1);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(132), indices);
        return b;
    }

    [Fact]
    public void LoadsHeaderAndDefaultsMissingMipCount()
    {
        var img = DdsImage.Load(Header(width: 8, height: 4, mips: 0, payload: 16));
        Assert.Equal((8, 4, DdsImage.HeaderSize), (img.Width, img.Height, DdsImage.HeaderSize));
        Assert.Equal(DdsFormat.Dxt1, img.Format);
        Assert.Equal(1, img.MipCount);
        Assert.True(DdsImage.IsDds(img.Data));
    }

    [Fact]
    public void RejectsMalformedOrUnsupportedHeaders()
    {
        Assert.Throws<InvalidDataException>(() => DdsImage.Load(new byte[10]));
        Assert.Throws<InvalidDataException>(() => DdsImage.Load(new byte[200]));
        Assert.Throws<InvalidDataException>(() => DdsImage.Load(Header("DXT5")));
        Assert.Throws<InvalidDataException>(() => DdsImage.Load(Header(payload: 4)));
        Assert.Throws<InvalidDataException>(() => DdsImage.Load(Header(width: 0)));
    }

    [Fact]
    public void DecodesDxt1OpaqueAndTransparentBlocks()
    {
        var red = DdsImage.Load(Dxt1(0xF800, 0x07E0, 0)).GetRgba();
        Assert.Equal(64, red.Length);
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, red[..4]);
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, red[60..64]);

        var clear = DdsImage.Load(Dxt1(0, 0, uint.MaxValue)).GetRgba();
        Assert.Equal(new byte[] { 0, 0, 0, 0 }, clear[..4]);
    }
}
