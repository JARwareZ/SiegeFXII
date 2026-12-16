using SiegeFX.Core.Assets;

namespace SiegeFX.Tests;

public class Ds2UiLayoutTests
{
    [Fact]
    public void ParsesAnchorCenterAndStretchFlags()
    {
        const string gas = """
            [t:interface,n:data_bar]
            {
                [t:window,n:window_right]
                {
                    b is_right_anchor = true;
                    i right_anchor = 216;
                    b is_bottom_anchor = true;
                    i bottom_anchor = 36;
                    b center_x = true;
                    b stretch_x = true;
                    i max_width = 368;
                    i max_height = 27;
                    rect = 584,564,602,603;
                }
                [t:window,n:plain]
                {
                    b is_right_anchor = false;
                    i right_anchor = 99;
                    rect = 0,0,10,10;
                }
            }
            """;
        var doc = Ds2UiDocument.Parse(gas);
        var right = doc.Widgets.Single(w => w.Name == "window_right");
        Assert.True(right.IsRightAnchor);
        Assert.Equal(216, right.RightAnchor);
        Assert.True(right.IsBottomAnchor);
        Assert.Equal(36, right.BottomAnchor);
        Assert.True(right.CenterX);
        Assert.True(right.StretchX);
        Assert.Equal(368, right.MaxWidth);
        Assert.Equal(27, right.MaxHeight);
        var plain = doc.Widgets.Single(w => w.Name == "plain");
        Assert.False(plain.IsRightAnchor);
        Assert.False(plain.IsBottomAnchor);
        Assert.False(plain.CenterX);
        Assert.False(plain.StretchX);
    }

    [Fact]
    public void HudLayoutUsesAnchorsScaleAndNoLetterboxShift()
    {
        var layout = Ds2UiLayout.ForHud(1280, 720);
        Assert.Equal(1.2f, layout.Scale, 4);

        var inventory = new Ds2UiWidget
        {
            Name = "button_inventory",
            Rect = new Ds2UiRect(2, 558, 54, 600),
            IsBottomAnchor = true,
            BottomAnchor = 42,
        };
        var inv = layout.Map(inventory);
        Assert.Equal(2.4f, inv.X0, 2);       // left edge, no +160 letterbox offset
        Assert.Equal(64.8f, inv.X1, 2);
        Assert.Equal(669.6f, inv.Y0, 2);
        Assert.Equal(720f, inv.Y1, 2);

        var rightWidget = new Ds2UiWidget
        {
            Name = "window_right",
            Rect = new Ds2UiRect(584, 564, 602, 603),
            IsRightAnchor = true,
            RightAnchor = 216,
            IsBottomAnchor = true,
            BottomAnchor = 36,
        };
        var right = layout.Map(rightWidget);
        Assert.Equal(1020.8f, right.X0, 2);  // 1280 - 216 * 1.2
        Assert.Equal(1042.4f, right.X1, 2);
        Assert.Equal(676.8f, right.Y0, 2);   // 720 - 36 * 1.2
        Assert.Equal(723.6f, right.Y1, 2);
        Assert.True(layout.Contains(rightWidget, 1030, 700));
        Assert.False(layout.Contains(rightWidget, 200, 700));

        var centered = new Ds2UiWidget
        {
            Name = "window_lag",
            Rect = new Ds2UiRect(384, 528, 416, 560),
            CenterX = true,
            IsBottomAnchor = true,
            BottomAnchor = 90,
        };
        var c = layout.Map(centered);
        Assert.Equal(620.8f, c.X0, 2);       // centered on viewport 640
        Assert.Equal(659.2f, c.X1, 2);
        Assert.Equal(612f, c.Y0, 2);
        Assert.Equal(650.4f, c.Y1, 2);

        var status = new Ds2UiWidget
        {
            Name = "window_status_bar",
            Rect = new Ds2UiRect(200, 563, 600, 600),
            CenterX = true,
            StretchX = true,
            TileUv = true,
            IsBottomAnchor = true,
            BottomAnchor = 37,
            Uv = new Ds2UiRect(0f, 0f, 1.519531f, 0.289063f),
        };
        var bar = layout.Map(status);
        Assert.Equal(240f, bar.X0, 2);       // 200 * 1.2
        Assert.Equal(1040f, bar.X1, 2);      // 1280 - 200 * 1.2
        Assert.Equal(675.6f, bar.Y0, 2);
        Assert.Equal(720f, bar.Y1, 2);
        var uv = layout.MapUv(status, status.Uv!.Value);
        Assert.Equal(1.519531f * (800f / 480f), uv.X1, 3);
        Assert.Equal(status.Uv.Value.Y1, uv.Y1, 6);

        // Authored 800x600 is the identity layout for every anchored widget.
        var native = Ds2UiLayout.ForHud(800, 600);
        Assert.Equal(1f, native.Scale, 6);
        Assert.Equal(new Ds2UiRect(584, 564, 602, 603), native.Map(rightWidget));
        Assert.Equal(new Ds2UiRect(200, 563, 600, 600), native.Map(status));
        Assert.Equal(status.Uv.Value, native.MapUv(status, status.Uv.Value));
    }
}
