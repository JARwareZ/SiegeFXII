using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2UiUvTests
{
    [Fact]
    public void UvHelperConvertsGasBottomUpToVisualTopDownOnce()
    {
        var gas = new Ds2UiRect(0.09375f, 0.109375f, 0.917969f, 0.84375f);
        var visual = Ds2UiUv.ToVisualTopDown(gas);
        Assert.Equal(0.09375f, visual.X0, 5);
        Assert.Equal(1f - 0.84375f, visual.Y0, 5);
        Assert.Equal(0.917969f, visual.X1, 5);
        Assert.Equal(1f - 0.109375f, visual.Y1, 5);
        // Round trip is an involution: never flip twice in one path.
        Assert.Equal(gas, Ds2UiUv.ToVisualTopDown(visual));
        Assert.Equal(Ds2UiUv.Full, Ds2UiUv.ToVisualTopDown(Ds2UiUv.Full));
    }
}
