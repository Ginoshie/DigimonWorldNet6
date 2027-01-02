using AngleSharp.Dom;
using Bunit;
using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class TrainingTests : WebTestBase
{
    [Test]
    public void Rows_ShouldShowWhatTheTrainingsGive_WhenEverythingIsFilledIn()
    {
        // Arrange
        (Data.Digimon, Data.KabuterimonIsRecruited, Data.HasTrainingManual) = (DigimonName.Birdramon, true, true);
        (Data.Hp, Data.Mp, Data.Off, Data.Def, Data.Speed, Data.Brains) = (1240, 980, 120, 135, 80, 104);
        (Data.GoalHp, Data.GoalOff, Data.GoalSpeed, Data.GoalBrains) = (2000, 200, 150, 150);
        Data.UpgradedStations = [TrainingStation.Hp];

        // Act
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Assert
        GetCells(sut, "HP").ShouldBe(["+136", "+3 Off", "6", "+10"]);
        GetCells(sut, "Offense").ShouldBe(["+10", "+2 Speed", "7", "+9"]);
        sut.FindAll("tr.good th").Select(name => name.TextContent).ShouldBe(["Offense", "Speed"]);
        sut.FindAll("tr.bad th").Select(name => name.TextContent).ShouldBe(["MP", "Brains"]);
        GetTotals(sut).ShouldBe(["24 trainings", "24h", "216 energy", "199 tiredness (2.8x)", "18x"]);
    }

    [Test]
    public void Goal_ShouldChangeTheTotalAndBeSaved_WhenTheUserFillsItIn()
    {
        // Arrange
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Act
        IElement GetInput() => GetRow(sut, "HP").QuerySelector("[data-label=Goal] input")!;
        GetInput().Focus();
        GetInput().Input("800");
        GetInput().Blur();

        // Assert
        GetTotals(sut)[0].ShouldBe("10 trainings");
        GetSavedData().GoalHp.ShouldBe(800);
    }

    [TestCase(GameVariant.Original, new[] { "MP", "Brains" })]
    [TestCase(GameVariant.Vice, new[] { "Brains" })]
    public async Task Upgraded_ShouldBeTogetherWithMpOnlyInTheOriginal_WhenBrainsIsTicked(GameVariant variant, string[] expected)
    {
        // Arrange
        await SetVersionAsync(Context, variant);
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Act
        GetRow(sut, "Brains").QuerySelector("[type=checkbox]")!.Change(true);

        // Assert
        sut.FindAll(".trainings tbody tr:has([checked]) th").Select(name => name.TextContent).ShouldBe(expected);
        GetSavedData().UpgradedStations.Count.ShouldBe(1);

        // Act
        GetRow(sut, "Brains").QuerySelector("[type=checkbox]")!.Change(false);

        // Assert
        sut.FindAll(".trainings [checked]").ShouldBeEmpty();
    }

    [Test]
    public void Upgrades_ShouldImproveTheirTrainingsAndBeSaved_WhenTicked()
    {
        // Arrange
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Act
        foreach (string name in new[] { "Kabuterimon", "Kuwagamon", "Training Manual" })
        {
            sut.Find($".upgrades [aria-label='{name}']").Change(true);
        }

        // Assert
        GetCells(sut, "HP")[0].ShouldBe("+104");
        GetCells(sut, "MP")[0].ShouldBe("+104");
        (GetSavedData().KabuterimonIsRecruited, GetSavedData().KuwagamonIsRecruited, GetSavedData().HasTrainingManual).ShouldBe((true, true, true));
    }

    [TestCase(".upgrades [aria-label='Kabuterimon']", KabuterimonTrainingNarratorText.KABUTERIMON_TEXT)]
    [TestCase(".upgrades [aria-label='Training Manual']", KabuterimonTrainingNarratorText.MANUAL_TEXT)]
    [TestCase(".trainings [aria-label='HP upgraded']", KabuterimonTrainingNarratorText.UPGRADED_TEXT)]
    public void Kabuterimon_ShouldTellAboutAnUpgrade_WhenTicked(string box, string expected)
    {
        // Arrange
        IRenderedComponent<Training> sut = Context.Render<Training>();
        string GetText() => sut.Find(".narrator p").TextContent;

        // Act & Assert
        sut.Find(box).Change(true);
        GetText().ShouldBe(expected);
        sut.Find(".narrator .repeat").Click();
        GetText().ShouldBe(KabuterimonTrainingNarratorText.INTRO_TEXT_WITH_EXTRA_COST);
        sut.FindAll(".narrator .repeat").ShouldBeEmpty();

        sut.Find(box).Change(false);
        sut.Find(box).Change(true);
        GetText().ShouldBe(expected);
        sut.Find(box).Change(false);
        GetText().ShouldBe(KabuterimonTrainingNarratorText.INTRO_TEXT_WITH_EXTRA_COST);
    }

    [Test]
    public void Foods_ShouldChangeTheGainsAndTheTotalAndBeSaved_WhenPicked()
    {
        // Arrange
        Data.GoalHp = 800;
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Act
        sut.Find(".trainee .field:not(.digimon) select").Change("Digipine");
        sut.Find(".totals select").Change("Giant Meat");

        // Assert
        GetCells(sut, "HP")[0].ShouldBe("+120");
        GetTotals(sut).ShouldBe(["7 trainings", "7h", "42 energy", "70 tiredness (1x)", "2x"]);
        (GetSavedData().Food, GetSavedData().EnergyFood).ShouldBe(("Digipine", "Giant Meat"));
    }

    [Test]
    public void Page_ShouldUseTheDefaults_WhenTheSavedFoodDoesNotExist()
    {
        // Arrange
        (Data.Food, Data.EnergyFood) = ("Pizza", "Pizza");

        // Act
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Assert
        GetCells(sut, "HP")[0].ShouldBe("+80");
        sut.Find(".totals select").GetAttribute("value").ShouldBe("Meat");
    }

    [Test]
    public void NextMove_ShouldFollowTheKnownMovesAndBeSaved_WhenTicked()
    {
        // Arrange
        Data.Brains = 104;
        IRenderedComponent<Training> sut = Context.Render<Training>();
        GetMoves(sut).ShouldBe(["Sonic Jab (10%)", "104/150 (6 trainings)"]);

        // Act
        sut.Find(".known-moves [aria-label='Spit Fire']").Change(true);

        // Assert
        GetMoves(sut)[0].ShouldBe("Heat Laser (25%)");
        sut.FindAll(".known-moves .check").Count.ShouldBe(7);
        GetSavedData().KnownMoves.ShouldBe([(byte)2]);

        // Act
        sut.Find(".known-moves [aria-label='Spit Fire']").Change(false);

        // Assert
        GetMoves(sut)[0].ShouldBe("Sonic Jab (10%)");
        GetSavedData().KnownMoves.ShouldBeEmpty();
    }

    [Test]
    public void KnownMoves_ShouldBeNone_WhenTheDigimonCannotLearnAny()
    {
        // Arrange
        Data.Digimon = DigimonName.Koromon;

        // Act
        IRenderedComponent<Training> sut = Context.Render<Training>();

        // Assert
        GetMoves(sut).ShouldBe(["None", "-"]);
        sut.Find(".known-moves").TextContent.Trim().ShouldBe("None");
    }

    private static List<string> GetMoves(IRenderedComponent<Training> sut) => sut.FindAll(".moves .bevel").Select(value => value.TextContent).ToList();

    private static IElement GetRow(IRenderedComponent<Training> sut, string name) => sut.FindAll(".trainings tbody tr").Single(row => row.QuerySelector("th")!.TextContent == name);

    // Without the cells that have an input.
    private static List<string> GetCells(IRenderedComponent<Training> sut, string name) => GetRow(sut, name).QuerySelectorAll("td:not(:has(input))").Select(cell => cell.TextContent).ToList();

    private static List<string> GetTotals(IRenderedComponent<Training> sut) => sut.FindAll(".totals .bevel").Select(total => total.TextContent).ToList();
}