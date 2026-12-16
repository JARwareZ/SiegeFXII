using SiegeFX.Core.Tank;
using SiegeFX.Runtime.Render;

namespace SiegeFX.Tests;

public class SoundTankSetTests
{
    [Fact]
    public void ResolvesDs2AliasesAndStemMatches()
    {
        var writer = new TankWriter();
        writer.Add("/sound/gui/s_ui_2d_frontend_tiny_button.wav", [1, 2, 3]);
        writer.Add("/sound/music/s_mu_tutorial_beach_01.mp3", [4, 5, 6]);
        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-sound-{Guid.NewGuid():N}.ds2res");
        try
        {
            writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            using var set = SoundTankSet.Open("Test", new[] { tmp });
            Assert.NotNull(set);

            Assert.True(set!.TryGetFile("/sound/effects/s_e_frontend_tiny_button.wav", out var aliasPath));
            Assert.Equal("/sound/gui/s_ui_2d_frontend_tiny_button.wav", aliasPath);

            Assert.True(set.TryExtract("/sound/effects/s_mu_Tutorial_Beach_01.wav", out var stemPath, out var bytes));
            Assert.Equal("/sound/music/s_mu_tutorial_beach_01.mp3", stemPath);
            Assert.Equal(new byte[] { 4, 5, 6 }, bytes);

            Assert.False(set.TryGetFile("/sound/effects/does_not_exist.wav", out _));
        }
        finally
        {
            File.Delete(tmp);
        }
    }
}
