using System.Text;
using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class FlickEncodingTests
{
    [Fact]
    public void DecodesUtf8ThenCp1252Fallback()
    {
        var utf8 = Encoding.UTF8.GetBytes("[a] { thread main { Report \"caf\u00E9\"; } }");
        var cp = new byte[] { (byte)'/', (byte)'/', (byte)' ', 0xA9, (byte)'\n', (byte)'[', (byte)'a', (byte)']', (byte)' ', (byte)'{', (byte)' ', (byte)'}', (byte)'\n', (byte)'[', (byte)'b', (byte)']', (byte)' ', (byte)'{', (byte)' ', (byte)'}', };
        var ud = FlickDocument.Load(utf8);
        Assert.Contains("caf\u00E9", ud.Sections[0].Threads[0].Body.Statements[0].Operands[0].Text);
        var cd = FlickDocument.Load(cp);
        Assert.Equal(2, cd.Sections.Count);
        Assert.Contains("\u00A9", cd.Source);
    }
}
