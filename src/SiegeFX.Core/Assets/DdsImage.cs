using System.Buffers.Binary;
using System.Text;

namespace SiegeFX.Core.Assets;

/// <summary>Block compression format stored in a DDS file's FourCC.</summary>
public enum DdsFormat
{
    Dxt1,
    Dxt3,
    Dxt5,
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
            "DXT3" => DdsFormat.Dxt3,
            "DXT5" => DdsFormat.Dxt5,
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

    /// <summary>Decodes the top mip into top-down RGBA (four bytes per pixel).</summary>
    public byte[] GetRgba()
    {
        int blocksX = (Width + 3) / 4;
        int blocksY = (Height + 3) / 4;
        var rgba = new byte[Width * Height * 4];
        Span<byte> block = stackalloc byte[64];

        int offset = HeaderSize;
        for (int by = 0; by < blocksY; by++)
        {
            for (int bx = 0; bx < blocksX; bx++, offset += BlockBytes)
            {
                DecodeBlock(Data.AsSpan(offset, BlockBytes), block);
                CopyBlock(block, rgba, bx, by);
            }
        }
        return rgba;
    }

    /// <summary>Converts the decoded top mip to the engine's bottom-up BGRA layout.</summary>
    public RawImage ToRawImage()
    {
        var rgba = GetRgba();
        var pixels = new byte[Width * Height * 4];
        int stride = Width * 4;
        for (int y = 0; y < Height; y++)
        {
            int src = y * stride;
            int dst = (Height - 1 - y) * stride;
            for (int x = 0; x < Width; x++, src += 4, dst += 4)
            {
                pixels[dst + 0] = rgba[src + 2];
                pixels[dst + 1] = rgba[src + 1];
                pixels[dst + 2] = rgba[src + 0];
                pixels[dst + 3] = rgba[src + 3];
            }
        }
        return new RawImage(Width, Height, 1, 0, pixels);
    }

    void DecodeBlock(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        switch (Format)
        {
            case DdsFormat.Dxt1:
                DecodeColorBlock(block, pixels, dxt1: true);
                break;
            case DdsFormat.Dxt3:
                DecodeDxt3(block, pixels);
                break;
            case DdsFormat.Dxt5:
                DecodeDxt5(block, pixels);
                break;
        }
    }

    static void DecodeColorBlock(ReadOnlySpan<byte> block, Span<byte> pixels, bool dxt1)
    {
        ushort c0 = BinaryPrimitives.ReadUInt16LittleEndian(block[..2]);
        ushort c1 = BinaryPrimitives.ReadUInt16LittleEndian(block[2..4]);
        Span<byte> palette = stackalloc byte[16];
        Expand565(c0, palette[..4]);
        Expand565(c1, palette[4..8]);

        if (dxt1 && c0 <= c1)
        {
            for (int i = 0; i < 3; i++)
                palette[8 + i] = (byte)((palette[i] + palette[4 + i]) / 2);
            palette[11] = 255;
            palette[12] = 0;
            palette[13] = 0;
            palette[14] = 0;
            palette[15] = 0;
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                palette[8 + i] = (byte)((2 * palette[i] + palette[4 + i]) / 3);
                palette[12 + i] = (byte)((palette[i] + 2 * palette[4 + i]) / 3);
            }
            palette[11] = 255;
            palette[15] = 255;
        }

        uint indices = BinaryPrimitives.ReadUInt32LittleEndian(block[4..8]);
        for (int i = 0; i < 16; i++)
        {
            int index = (int)((indices >> (i * 2)) & 3);
            palette.Slice(index * 4, 4).CopyTo(pixels.Slice(i * 4, 4));
        }
    }

    static void DecodeDxt3(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        DecodeColorBlock(block[8..], pixels, dxt1: false);
        for (int i = 0; i < 16; i++)
        {
            int nibble = (block[i >> 1] >> ((i & 1) * 4)) & 0xF;
            pixels[i * 4 + 3] = (byte)(nibble * 17);
        }
    }

    static void DecodeDxt5(ReadOnlySpan<byte> block, Span<byte> pixels)
    {
        DecodeColorBlock(block[8..], pixels, dxt1: false);
        byte a0 = block[0], a1 = block[1];
        Span<byte> alpha = stackalloc byte[8];
        alpha[0] = a0;
        alpha[1] = a1;
        if (a0 > a1)
        {
            for (int i = 2; i < 8; i++)
                alpha[i] = (byte)(((8 - i) * a0 + (i - 1) * a1) / 7);
        }
        else
        {
            for (int i = 2; i < 6; i++)
                alpha[i] = (byte)(((6 - i) * a0 + (i - 1) * a1) / 5);
            alpha[6] = 0;
            alpha[7] = 255;
        }

        ulong bits = 0;
        for (int i = 0; i < 6; i++)
            bits |= (ulong)block[2 + i] << (i * 8);
        for (int i = 0; i < 16; i++)
            pixels[i * 4 + 3] = alpha[(int)((bits >> (i * 3)) & 7)];
    }

    static void Expand565(ushort color, Span<byte> rgba)
    {
        int r = (color >> 11) & 31;
        int g = (color >> 5) & 63;
        int b = color & 31;
        rgba[0] = (byte)((r << 3) | (r >> 2));
        rgba[1] = (byte)((g << 2) | (g >> 4));
        rgba[2] = (byte)((b << 3) | (b >> 2));
        rgba[3] = 255;
    }

    void CopyBlock(ReadOnlySpan<byte> block, byte[] rgba, int bx, int by)
    {
        for (int py = 0; py < 4; py++)
        {
            int y = by * 4 + py;
            if (y >= Height) continue;
            int row = y * Width * 4;
            for (int px = 0; px < 4; px++)
            {
                int x = bx * 4 + px;
                if (x >= Width) continue;
                block.Slice((py * 4 + px) * 4, 4).CopyTo(rgba.AsSpan(row + x * 4, 4));
            }
        }
    }
}
