using AngleSharp.Dom;
using Bunit;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Web.Components;
using Domain;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Components;

[TestFixture]
public sealed class HistoricEvolutionPickerTests : WebTestBase
{
    private const GameVariant VICE = GameVariant.Vice;

    [Test]
    public void Render_ShouldShowEveryDigimonOfTheVersionUnselected_WhenNothingWasSaved()
    {
        // Act
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(GameVariant.Original);

        // Assert
        sut.FindAll(".icon-button").Select(button => button.GetAttribute("data-tip")).ShouldBe(GetAll(GameVariant.Original).Select(digimon => digimon.ToString()));
        sut.FindAll("[aria-pressed=true]").ShouldBeEmpty();
        sut.FindAll(".picks .button").Select(button => button.TextContent).ShouldBe(["All Fresh", "No Fresh", "All In-Training", "No In-Training", "All Rookie", "No Rookie", "All Champion", "No Champion", "All Ultimate", "No Ultimate", "Select all", "Select none"]);
    }

    [Test]
    public void DigimonButton_ShouldSelectAndDeselect_WhenClickedTwice()
    {
        // Arrange
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(GameVariant.Original);

        // Act & Assert
        sut.Find("[data-tip=Agumon]").Click();
        Data.HistoricEvolutions.ShouldBe([DigimonName.Agumon]);
        sut.Find("[data-tip=Agumon]").GetAttribute("aria-pressed").ShouldBe("true");

        sut.Find("[data-tip=Agumon]").Click();
        Data.HistoricEvolutions.ShouldBeEmpty();
        sut.Find("[data-tip=Agumon]").GetAttribute("aria-pressed").ShouldBe("false");
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    public void SelectAll_ShouldSelectEveryDigimonOfTheVersionOnce_WhenOneWasAlreadySelected(GameVariant variant)
    {
        // Arrange
        Data.HistoricEvolutions.Add(DigimonName.Greymon);
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(variant);

        // Act
        FindButton(sut, "Select all").Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe(GetAll(variant), ignoreOrder: true);
        sut.FindAll("[aria-pressed=false]").ShouldBeEmpty();
    }

    [Test]
    public void SelectNone_ShouldClearEverything_WhenDigimonOfAnotherVersionAreSelected()
    {
        // Arrange
        Data.HistoricEvolutions.AddRange([DigimonName.Agumon, DigimonName.Machinedramon]);
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(GameVariant.Original);

        // Act
        FindButton(sut, "Select none").Click();

        // Assert
        Data.HistoricEvolutions.ShouldBeEmpty();
        sut.FindAll("[aria-pressed=true]").ShouldBeEmpty();
    }

    [Test]
    public void StageAllButton_ShouldSelectOnlyThatStage_ForEveryStage([Values] EvolutionStage stage)
    {
        // Arrange
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);

        // Act
        FindStageButton(sut, "All", stage).Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe(DigimonDisplayOrder.Get(VICE, stage), ignoreOrder: true);
    }

    [Test]
    public void StageAllButton_ShouldAddOnlyTheMissingDigimon_WhenAPartIsSelected()
    {
        // Arrange
        Data.HistoricEvolutions.AddRange([DigimonName.Agumon, DigimonName.Greymon]);
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);

        // Act
        FindStageButton(sut, "All", EvolutionStage.Rookie).Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe([.. DigimonDisplayOrder.Get(VICE, EvolutionStage.Rookie), DigimonName.Greymon], ignoreOrder: true);
    }

    [Test]
    public void StageAllButton_ShouldChangeNothing_WhenTheStageIsAlreadyComplete()
    {
        // Arrange
        Data.HistoricEvolutions.AddRange(GetAll(VICE));
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);

        // Act
        FindStageButton(sut, "All", EvolutionStage.Champion).Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe(GetAll(VICE));
    }

    [Test]
    public void StageNoneButton_ShouldClearOnlyThatStage_ForEveryStage([Values] EvolutionStage stage)
    {
        // Arrange
        Data.HistoricEvolutions.AddRange(GetAll(VICE));
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);

        // Act
        FindStageButton(sut, "No", stage).Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe(GetAll(VICE).Except(DigimonDisplayOrder.Get(VICE, stage)), ignoreOrder: true);
        GetSavedData().HistoricEvolutions.ShouldBe(Data.HistoricEvolutions);
    }

    [Test]
    public void StageNoneButton_ShouldKeepDigimonThatAreNotShown_WhenTheyBelongToAnotherVersion()
    {
        // Arrange
        Data.HistoricEvolutions.AddRange([DigimonName.MetalGreymon, DigimonName.Machinedramon]);
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(GameVariant.Original);

        // Act
        FindStageButton(sut, "No", EvolutionStage.Ultimate).Click();

        // Assert
        Data.HistoricEvolutions.ShouldBe([DigimonName.Machinedramon]);
    }

    [Test]
    public void Buttons_ShouldPassTheChoiceToTheEngineAndTheBrowser_WhenClicked()
    {
        // Arrange
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(GameVariant.Original);
        IEnumerable<DigimonName> fresh = DigimonDisplayOrder.Get(GameVariant.Original, EvolutionStage.Fresh);

        // Act & Assert
        FindStageButton(sut, "All", EvolutionStage.Fresh).Click();
        Session.HistoricEvolutions.ShouldBe(fresh, ignoreOrder: true);
        GetSavedData().HistoricEvolutions.ShouldBe(fresh, ignoreOrder: true);

        FindButton(sut, "Select all").Click();
        Session.HistoricEvolutions.Count.ShouldBe(GetAll(GameVariant.Original).Count);
        GetSavedData().HistoricEvolutions.Count.ShouldBe(GetAll(GameVariant.Original).Count);

        FindButton(sut, "Select none").Click();
        Session.HistoricEvolutions.ShouldBeEmpty();
        GetSavedData().HistoricEvolutions.ShouldBeEmpty();
    }

    [Test]
    public void Fold_ShouldOpenAndShutOnlyItsStage_WhenClicked()
    {
        // Arrange
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);

        // Act & Assert
        sut.FindAll(".fold[aria-expanded=true]").ShouldBeEmpty();

        sut.Find(".stage.rookie .fold").Click();
        sut.FindAll(".fold[aria-expanded=true]").Single().TextContent.ShouldStartWith("ROOKIE");

        sut.Find(".stage.rookie .fold").Click();
        sut.FindAll(".fold[aria-expanded=true]").ShouldBeEmpty();
    }

    [Test]
    public void StagePicks_ShouldSelectAndClearTheStageAndShowTheCount_WhenClicked()
    {
        // Arrange
        Data.HistoricEvolutions.Add(DigimonName.Greymon);
        IRenderedComponent<HistoricEvolutionPicker> sut = RenderPicker(VICE);
        List<DigimonName> rookies = DigimonDisplayOrder.Get(VICE, EvolutionStage.Rookie).ToList();

        // Act & Assert
        sut.FindAll(".stage.rookie .stage-picks .button")[0].Click();
        Data.HistoricEvolutions.ShouldBe([DigimonName.Greymon, .. rookies], ignoreOrder: true);
        sut.Find(".stage.rookie .fold span").TextContent.ShouldBe($"{rookies.Count} of {rookies.Count}");

        sut.FindAll(".stage.rookie .stage-picks .button")[1].Click();
        Data.HistoricEvolutions.ShouldBe([DigimonName.Greymon]);
        sut.Find(".stage.rookie .fold span").TextContent.ShouldBe($"0 of {rookies.Count}");
    }

    private IRenderedComponent<HistoricEvolutionPicker> RenderPicker(GameVariant variant) =>
        Context.Render<HistoricEvolutionPicker>(parameters => parameters.Add(picker => picker.GameVariant, variant));

    private static List<DigimonName> GetAll(GameVariant variant) =>
        Enum.GetValues<EvolutionStage>().SelectMany(stage => DigimonDisplayOrder.Get(variant, stage)).ToList();

    private static IElement FindStageButton(IRenderedComponent<HistoricEvolutionPicker> sut, string action, EvolutionStage stage) =>
        FindButton(sut, $"{action} {(stage == EvolutionStage.InTraining ? "In-Training" : stage)}");

    private static IElement FindButton(IRenderedComponent<HistoricEvolutionPicker> sut, string text) =>
        sut.FindAll(".picks .button").Single(button => button.TextContent == text);
}