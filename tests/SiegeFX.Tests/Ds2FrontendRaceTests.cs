using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

public class Ds2FrontendRaceTests
{
    const string Gas = """
        [race_descriptions]
        {
            [human]
            {
                gender = true;
                screen_name = "Human";
                description = "Racial Bonus:\n\nHumans are adaptable.";
            }
            [elf]
            {
                gender = true;
                screen_name = "Elf";
                description = "Elves love learning.";
            }
            [half_giant]
            {
                gender = false;
                screen_name = "Half-Giant";
                description = "Half-Giants are sturdy.";
            }
            [dryad]
            {
                gender = false;
                screen_name = "Dryad";
                description = "Dryads are nature mages.";
            }
        }
        """;

    [Fact]
    public void ParsesRaceNamesDescriptionsAndGenderFlags()
    {
        var races = Ds2FrontendRace.ParseRaceDescriptions(Gas);
        Assert.Equal(4, races.Count);
        Assert.Equal(new[] { "human", "elf", "half_giant", "dryad" },
            races.Select(r => r.Key));
        Assert.Equal("Human", races[0].ScreenName);
        Assert.Equal("Half-Giant", races[2].ScreenName);
        Assert.True(races[0].HasGender);
        Assert.False(races[2].HasGender);
        Assert.Contains("Racial Bonus", races[0].Description);
        Assert.Equal("Elves love learning.", races[1].Description);
    }

    [Fact]
    public void MapsRacesAndGenderToAuthoredHeroTemplates()
    {
        var races = Ds2FrontendRace.ParseRaceDescriptions(Gas);
        Assert.Equal("hero_human_male", races[0].TemplateFor(false));
        Assert.Equal("hero_human_female", races[0].TemplateFor(true));
        Assert.Equal("hero_elf_male", races[1].TemplateFor(false));
        Assert.Equal("hero_elf_female", races[1].TemplateFor(true));
        Assert.Equal("hero_halfgiant", races[2].TemplateFor(false));
        Assert.Equal("hero_halfgiant", races[2].TemplateFor(true));
        Assert.Equal("hero_dryad", races[3].TemplateFor(false));
    }

    [Fact]
    public void MissingOrBrokenGasYieldsNoRaces()
    {
        Assert.Empty(Ds2FrontendRace.ParseRaceDescriptions(null));
        Assert.Empty(Ds2FrontendRace.ParseRaceDescriptions(""));
        Assert.Empty(Ds2FrontendRace.ParseRaceDescriptions("[not_races] { x = 1; }"));
    }
}
