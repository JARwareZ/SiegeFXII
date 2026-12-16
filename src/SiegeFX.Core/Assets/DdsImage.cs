using System.Buffers.Binary;
using System.Text;

namespace SiegeFX.Core.Assets;

/// <summary>Block compression format stored in a DDS file's FourCC.</summary>
public enum DdsFormat
{
    Dxt1,
}

/// <summary>
/// DirectDraw Surface (.dds) texture, the format Dungeon Siege II uses for
/// nearly all of its art in place of DS1's .raw files. Loads and validates the
/// 128-byte header and guarantees the top mip's compressed blocks are present.
/// </summary>
public sealed class DdsImage
{
    public const int HeaderSize = 128;
    public const int MaxDimension = RawImage.MaxDimension;

    const uint DdpfFourCc = 0x4;

    public int Width { get; }
    public int Height { get; }
    public DdsFormat Format { get; }
    public int MipCount { get; }
    public string FourCC { get; }
    public byte[] Data { get; }

    DdsImage(int width, int height, DdsFormat format, int mipCount, string fourCC, byte[] data)
    {
        Width = width;
        Height = height;
        Format = format;
        MipCount = mipCount;
        FourCC = fourCC;
        Data = data;
    }

    public static bool IsDds(ReadOnlySpan<byte> data) =>
        data.Length >= HeaderSize &&
        data[0] == 'D' && data[1] == 'D' && data[2] == 'S' && data[3] == ' ';

    public static DdsImage Load(byte[] data)
    {
        if (data.Length < HeaderSize)
            throw new InvalidDataException($"DDS too small: {data.Length} bytes");
        if (!IsDds(data))
            throw new InvalidDataException("Not a DDS image (missing 'DDS ' magic)");

        var headerSize = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4));
        if (headerSize != 124)
            throw new InvalidDataException($"DDS header size {headerSize} != 124");

        int height = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(12));
        int width = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(16));
        if (width <= 0 || height <= 0 || width > MaxDimension || height > MaxDimension)
            throw new InvalidDataException($"DDS dimensions out of range: {width}x{height}");

        int mipCount = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(28));
        if (mipCount == 0) mipCount = 1;

        int pfSize = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(76));
        uint pfFlags = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(80));
        if (pfSize != 32)
            throw new InvalidDataException($"DDS pixel format size {pfSize} != 32");
        if ((pfFlags & DdpfFourCc) == 0)
            throw new InvalidDataException($"Unsupported DDS pixel format flags 0x{pfFlags:X}");

        string fourCC = Encoding.ASCII.GetString(data, 84, 4);
        DdsFormat format = fourCC switch
        {
            "DXT1" => DdsFormat.Dxt1,
            _ => throw new InvalidDataException($"Unsupported DDS FourCC '{fourCC}'"),
        };

        var image = new DdsImage(width, height, format, mipCount, fourCC, data);
        image.ValidateTopMip();
        return image;
    }

    int BlockBytes => Format == DdsFormat.Dxt1 ? 8 : 16;

    void ValidateTopMip()
    {
        long blocksX = (Width + 3) / 4;
        long blocksY = (Height + 3) / 4;
        long need = HeaderSize + blocksX * blocksY * BlockBytes;
        if (Data.Length < need)
            throw new InvalidDataException(
                $"DDS pixel data truncated: need {need} bytes, have {Data.Length}");
    }
}
