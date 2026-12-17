using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2PanelLayoutTests
{
        [Fact]
        public void FitLayoutMapsAuthoredRectsAndHitTestsTopmostWidget()
        {
            var doc = Ds2PanelFixtures.ParsePanel();
            var xf = Ds2PanelRenderer.Transform(doc, 1280, 720);
            Assert.Equal(1.5f, xf.Scale, 4);
            Assert.Equal(160f, xf.OffsetX, 3);
            Assert.Equal(0f, xf.OffsetY, 3);
            var mapped = xf.Map(doc.Find("resume_button")!.Rect);
            Assert.Equal(640f, mapped.X0, 2);
            Assert.Equal(360f, mapped.Y0, 2);
            Assert.Equal(880f, mapped.X1, 2);
            Assert.Equal(408f, mapped.Y1, 2);

            var hit = Ds2PanelRenderer.HitDocument(doc, 1280, 720, 700, 380);
            Assert.Equal("resume_button", hit!.Name);
            Assert.Null(Ds2PanelRenderer.HitDocument(doc, 1280, 720, 100, 100));
            Assert.Null(Ds2PanelRenderer.HitDocument(doc, 1280, 720, 700, 380,
                w => w.Name != "resume_button"));

            var menu = Ds2PanelRenderer.Transform(new Ds2PanelDocument
            {
                AuthoredWidth = 800, AuthoredHeight = 600,
                Widgets = Array.Empty<Ds2PanelWidget>(),
            }, 1280, 720);
            Assert.Equal(1.2f, menu.Scale, 4);
            Assert.Equal(160f, menu.OffsetX, 2);
        }
}
