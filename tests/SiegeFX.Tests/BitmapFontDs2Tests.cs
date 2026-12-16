using System.Buffers.Binary;
using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class BitmapFontDs2Tests
{
    // Minimal RAW atlas: 32x16 BGRA with one magenta marker row. Four markers
    // produce cells for codepoints 65..68 (A..D), all sharing the marker row.
    static byte[] TinyAtlas()
    {
        const int w = 32, h = 16;
        var bytes = new byte[16 + w * h * 4];
        Encoding.ASCII.GetBytes("ipaR8888").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(8), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(10), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(12), w);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(14), h);
        foreach (int x in new[] { 4, 10, 16, 22 })
        {
            int o = 16 + (15 * w + x) * 4;
            bytes[o + 0] = 255; // B
            bytes[o + 1] = 0;   // G
            bytes[o + 2] = 255; // R
            bytes[o + 3] = 0;
        }
        return bytes;
    }

    static string WriteTank(params (string Path, byte[] Bytes)[] files)
    {
        var writer = new TankWriter();
        foreach (var (path, bytes) in files) writer.Add(path, bytes);
        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-font-{Guid.NewGuid():N}.ds2res");
        writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        return tmp;
    }

    static string FontGas(params string[] names)
    {
        var sb = new StringBuilder();
        foreach (var name in names)
        {
            sb.AppendLine($"[t:font,n:{name}]");
            sb.AppendLine("{");
            sb.AppendLine("    endrange = 80;");
            sb.AppendLine("    height = 8;");
            sb.AppendLine("    startrange = 65;");
            sb.AppendLine($"    texture = {name};");
            sb.AppendLine("}");
        }
        return sb.ToString();
    }

    [Fact]
    public void HudFontFallsBackToDs2Family()
    {
        var atlas = TinyAtlas();
        var gas = FontGas("b_gui_fnt_12p_slyph-white");
        var tmp = WriteTank(
            ("/ui/fonts/fonts.gas", Encoding.UTF8.GetBytes(gas)),
            ("/art/bitmaps/gui/fonts/b_gui_fnt_12p_slyph-white.raw", atlas));
        try
        {
            using var tank = TankFile.Open(tmp);
            var resolver = new AssetResolver();
            resolver.Add(new TankReader(tank), "Objects.ds2res");

            var font = BitmapFont.TryLoadHud(resolver, "12p");

            Assert.NotNull(font);
            Assert.Equal("b_gui_fnt_12p_slyph-white", font!.Name);
            var glyph = font.Find('A');
            Assert.NotNull(glyph);
            Assert.Equal(4, glyph!.Value.Width);
        }
        finally { File.Delete(tmp); }
    }

    [Fact]
    public void HudFontKeepsDs1FamilyPreferredWhenBothExist()
    {
        var atlas = TinyAtlas();
        var gas = FontGas("b_gui_fnt_12p_copperplate-light", "b_gui_fnt_12p_slyph-white");
        var tmp = WriteTank(
            ("/ui/fonts/fonts.gas", Encoding.UTF8.GetBytes(gas)),
            ("/art/bitmaps/gui/fonts/b_gui_fnt_12p_copperplate-light.raw", atlas));
        try
        {
            using var tank = TankFile.Open(tmp);
            var resolver = new AssetResolver();
            resolver.Add(new TankReader(tank), "Logic.dsres");

            var font = BitmapFont.TryLoadHud(resolver, "12p");

            Assert.NotNull(font);
            Assert.Equal("b_gui_fnt_12p_copperplate-light", font!.Name);
        }
        finally { File.Delete(tmp); }
    }
}
