using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2UiMenuLayoutTests
{
    [Fact]
    public void MenuLayoutStaysCenteredAndHonorsExplicitAnchors()
    {
        var layout = Ds2UiLayout.ForMenu(1280, 720);
        Assert.Equal(1.2f, layout.Scale, 4);
        Assert.Equal(160f, layout.OffsetX, 3);
        Assert.Equal(0f, layout.OffsetY, 3);

        var button = new Ds2UiWidget
        {
            Rect = new Ds2UiRect(299, 241, 510, 288),
        };
        var mapped = layout.Map(button);
        Assert.Equal(518.8f, mapped.X0, 2);
        Assert.Equal(289.2f, mapped.Y0, 2);
        Assert.Equal(772f, mapped.X1, 2);
        Assert.Equal(345.6f, mapped.Y1, 2);

        var anchored = new Ds2UiWidget
        {
            Rect = new Ds2UiRect(584, 564, 602, 603),
            IsRightAnchor = true,
            RightAnchor = 216,
            IsBottomAnchor = true,
            BottomAnchor = 36,
        };
        var a = layout.Map(anchored);
        Assert.Equal(1020.8f, a.X0, 2);
        Assert.Equal(676.8f, a.Y0, 2);
    }

    [Fact]
    public void MapUvLeavesOrdinaryWidgetsUntouched()
    {
        var layout = Ds2UiLayout.ForHud(1280, 720);
        var awp = new Ds2UiWidget
        {
            Rect = new Ds2UiRect(7, 67, 84, 78),
            Uv = new Ds2UiRect(0.046875f, 0.140625f, 0.648437f, 0.226563f),
        };
        Assert.Equal(awp.Uv.Value, layout.MapUv(awp, awp.Uv.Value));
    }
}
