using SiegeFX.Runtime;
using SiegeFX.Runtime.Render.Hud;
using static SiegeFX.Tests.Ds2FrontendFlowFixtures;

namespace SiegeFX.Tests;

public class Ds2FrontendFlowLaunchTests
{
    [Fact]
    public void DifficultyChoosesRuntimeLevelAndBackReturnsToCreateParty()
    {
        var flow = NewFlow();
        flow.OpenDifficulty();
        var doc = flow.CurrentDocument!;
        Click(flow, doc, "button_hard");
        Assert.Equal(GameDifficulty.Hard, flow.SelectedDifficulty);
        Assert.Equal(Ds2FrontendAction.LaunchRegion, flow.ConsumeAction());
        Assert.Equal(Ds2FrontendAction.None, flow.ConsumeAction());
        Click(flow, flow.CurrentDocument!, "button_easy");
        Assert.Equal(GameDifficulty.Easy, flow.SelectedDifficulty);
        Click(flow, flow.CurrentDocument!, "button_back");
        Assert.Equal(Ds2FrontendScreen.CreateParty, flow.Screen);
    }

    [Fact]
    public void MultiplayerProviderShowsAuthoredNoticeWithoutNetworking()
    {
        var flow = NewFlow();
        flow.OpenMultiplayer();
        var doc = flow.CurrentDocument!;
        Click(flow, doc, "button_internet");
        Assert.True(flow.IsModalOpen);
        Assert.Contains("not available", flow.ModalText);
        Assert.Equal(flow.ModalText, flow.TextFor(flow.ModalDocument!.Find("dialog_text_box")!));
        Click(flow, flow.ModalDocument!, "dialog_button_center");
        Assert.False(flow.IsModalOpen);
        Assert.Equal(Ds2FrontendScreen.Multiplayer, flow.Screen);
        Click(flow, flow.CurrentDocument!, "button_back");
        Assert.Equal(Ds2FrontendScreen.MainMenu, flow.Screen);
    }
}
