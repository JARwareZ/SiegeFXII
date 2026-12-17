using SiegeFX.Runtime.Render.Hud;
using Silk.NET.Input;
using static SiegeFX.Tests.Ds2FrontendFlowFixtures;

namespace SiegeFX.Tests;

public class Ds2FrontendFlowTests
{
    [Fact]
    public void AboutClosesBackToMainMenuAndEscapeMirrorsBack()
    {
        var flow = NewFlow();
        flow.OpenAbout();
        Assert.Equal(Ds2FrontendScreen.About, flow.Screen);
        Assert.NotNull(flow.CurrentDocument);
        Click(flow, flow.CurrentDocument!, "button_close");
        Assert.Equal(Ds2FrontendScreen.MainMenu, flow.Screen);
        flow.OpenAbout();
        Assert.True(flow.OnKey(Key.Escape));
        Assert.Equal(Ds2FrontendScreen.MainMenu, flow.Screen);
    }

    [Fact]
    public void ChooseHeroDisablesContinueAndDeleteWithoutSaves()
    {
        var flow = NewFlow();
        flow.OpenSinglePlayer();
        var doc = flow.CurrentDocument!;
        Assert.True(flow.IsDisabled(doc.Find("button_delete")!));
        Assert.True(flow.IsDisabled(doc.Find("button_next")!));
        Assert.False(flow.IsVisible(doc.Find("text_hero_name")!));
        Click(flow, doc, "button_next");
        Assert.Equal(Ds2FrontendScreen.SinglePlayer, flow.Screen);
        Click(flow, doc, "button_create_new");
        Assert.Equal(Ds2FrontendScreen.CreateParty, flow.Screen);
        flow.OnKey(Key.Escape);
        Assert.Equal(Ds2FrontendScreen.SinglePlayer, flow.Screen);
        Click(flow, flow.CurrentDocument!, "button_back");
        Assert.Equal(Ds2FrontendScreen.MainMenu, flow.Screen);
    }

    [Fact]
    public void SavedHeroesEnableContinueAndDelete()
    {
        var flow = NewFlow(saves: true);
        flow.OpenSinglePlayer();
        var doc = flow.CurrentDocument!;
        Assert.False(flow.IsDisabled(doc.Find("button_next")!));
        Assert.False(flow.IsDisabled(doc.Find("button_delete")!));
        Assert.True(flow.IsVisible(doc.Find("text_hero_name")!));
    }

    [Fact]
    public void CreatePartyValidatesNameAndCyclesRaceGender()
    {
        var flow = NewFlow();
        flow.OpenCreateParty();
        var doc = flow.CurrentDocument!;
        Assert.False(flow.IsVisible(doc.Find("button_back_main")!));
        Assert.Equal("Human", flow.TextFor(doc.Find("text_race_name")!));
        Click(flow, doc, "button_next");
        Assert.True(flow.IsModalOpen);
        Assert.NotNull(flow.ModalDocument);
        Click(flow, flow.ModalDocument!, "button_select_name_okay");
        Assert.False(flow.IsModalOpen);
        Assert.Equal(Ds2FrontendScreen.CreateParty, flow.Screen);

        foreach (var c in "Ayla") flow.OnChar(c);
        flow.OnChar('\b');
        flow.OnChar('a');
        Assert.Equal("Ayla", flow.HeroName);
        Assert.Equal("Ayla", flow.TextFor(doc.Find("name_edit_box")!));
        Click(flow, flow.CurrentDocument!, "button_race_next");
        Assert.Equal(1, flow.RaceIndex);
        Assert.Equal("Elf", flow.TextFor(flow.CurrentDocument!.Find("text_race_name")!));
        Click(flow, flow.CurrentDocument!, "button_gender_next");
        Assert.True(flow.Female);
        Assert.Equal("hero_elf_female", flow.SelectedHeroTemplate);
        Click(flow, flow.CurrentDocument!, "button_race_next");
        Assert.Equal(2, flow.RaceIndex);
        Assert.False(flow.Female);
        Assert.True(flow.IsDisabled(flow.CurrentDocument!.Find("button_gender_next")!));
        Assert.Equal("hero_halfgiant", flow.SelectedHeroTemplate);
        Click(flow, flow.CurrentDocument!, "button_next");
        Assert.Equal(Ds2FrontendScreen.Difficulty, flow.Screen);
    }

}
