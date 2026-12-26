using AngleSharp.Dom;
using Bunit;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Frontend.Web.Pages;
using DigimonWorld.Frontend.Web.Services;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class EvolutionTreeTests : WebTestBase
{
    [Test]
    public void Render_ShouldShowAColumnAndANodePerEvolution()
    {
        // Arrange
        List<string> expected = EvolutionPathProvider.GetEvolutionCriteria(DigimonName.Agumon).Select(criteria => criteria.EvolutionResult.ToString()).ToList();

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        expected.ShouldNotBeEmpty();
        GetColumns(sut, "th").ShouldBe(expected);
        sut.FindAll(".graph img").Select(image => image.GetAttribute("alt")).ShouldBe([nameof(DigimonName.Agumon), .. expected], ignoreOrder: true);
        sut.FindAll(".graph [data-tip]").Select(icon => icon.GetAttribute("data-tip")).ShouldBe([nameof(DigimonName.Agumon), .. expected], ignoreOrder: true);
        sut.FindAll("[title]").ShouldBeEmpty();
    }

    [Test]
    public void Winner_ShouldBeTheEvolutionOfTheCalculator_WhenTheStatsAreFilledIn()
    {
        // Arrange
        (Data.Off, Data.Def, Data.Speed, Data.Brains, Data.Weight, Data.Discipline) = (503, 999, 200, 200, 30, 95);
        EvolutionResult expected = ServiceRelay.CalculateEvolutionResult(Data.ToInput());

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        GetColumns(sut, "th.met").ShouldBe([expected.ToString()]);
        sut.Find(".criteria th.met").TextContent.ShouldContain("You get this one");
        GetRow(sut, "Score").QuerySelectorAll(".met").Length.ShouldBe(1);
    }

    [TestCase(false, DigimonName.Tyrannomon)]
    [TestCase(true, DigimonName.Greymon)]
    public async Task Winner_ShouldDependOnTheHistoricEvolutions(bool isHistoric, DigimonName expected)
    {
        // Arrange
        (Data.Off, Data.Def, Data.Speed, Data.Brains, Data.Weight, Data.Discipline) = (503, 999, 200, 200, 30, 95);

        if (isHistoric)
        {
            Data.HistoricEvolutions.Add(DigimonName.Tyrannomon);
        }

        await SetVersionAsync(Context, GameVariant.Vice);

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        GetColumns(sut, "th.met").ShouldBe([expected.ToString()]);
    }

    [Test]
    public void Columns_ShouldChange_WhenAnotherDigimonIsPicked()
    {
        // Arrange
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Act
        sut.Find(".digimon select").Change(nameof(DigimonName.Botamon));

        // Assert
        GetColumns(sut, "th").ShouldBe([nameof(DigimonName.Koromon)]);
        GetColumns(sut, "th.met").ShouldBe([nameof(DigimonName.Koromon)]);
    }

    [Test]
    public void Render_ShouldSayThereAreNoEvolutions_WhenTheDigimonIsAnUltimate()
    {
        // Arrange
        Data.Digimon = DigimonName.MetalGreymon;

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        sut.FindAll(".criteria").ShouldBeEmpty();
        sut.Find(".none").TextContent.ShouldContain("MetalGreymon is an Ultimate");
    }

    [Test]
    public void SpecialEvolutions_ShouldBeThoseOfTheDigimon()
    {
        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        GetNames(sut, ".specials h3").ShouldBe(SpecialEvolutionProvider.GetAvailableSpecialEvolutions(DigimonName.Agumon).Select(special => special.Name));
    }

    [Test]
    public void SpecialEvolutions_ShouldSayThereAreNone_WhenTheDigimonHasNone()
    {
        // Arrange
        Data.Digimon = DigimonName.Botamon;

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        sut.Find(".specials").TextContent.ShouldContain("Botamon has no special evolutions.");
    }

    [Test]
    public void Criteria_ShouldTurnGreen_WhenTheStatIsFilledInNextToThem()
    {
        // Arrange
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();
        GetRow(sut, "Off").QuerySelectorAll(".met").ShouldBeEmpty();

        // Act
        GetRow(sut, "Off").QuerySelector("input")!.Focus();
        GetRow(sut, "Off").QuerySelector("input")!.Input("999");
        GetRow(sut, "Off").QuerySelector("input")!.Blur();

        // Assert
        Data.Off.ShouldBe(999);
        GetRow(sut, "Off").QuerySelectorAll(".met").Length.ShouldBe(EvolutionPathProvider.GetEvolutionCriteria(DigimonName.Agumon).Count(criteria => criteria.Stats.Off > 0));
    }

    [Test]
    public void Rows_ShouldHaveAFieldForEveryStatOnce()
    {
        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        sut.FindAll(".criteria input").Select(input => input.GetAttribute("aria-label")).ShouldBe(StatField.All.Select(field => field.Label), ignoreOrder: true);
        sut.FindAll(".criteria tbody tr:has(input)").ShouldAllBe(row => row.QuerySelector("th")!.TextContent == row.QuerySelector("input")!.GetAttribute("aria-label"));
    }

    [Test]
    public async Task DigimonRow_ShouldOnlyShowTheOneThatAnEvolutionAsksFor([Values(GameVariant.Original, GameVariant.Vice)] GameVariant variant)
    {
        // Arrange
        await SetVersionAsync(Context, variant);

        // Act
        IRenderedComponent<EvolutionTree> sut = Context.Render<EvolutionTree>();

        // Assert
        GetRow(sut, "Digimon").QuerySelectorAll("img").Select(image => image.GetAttribute("alt")).ShouldBe([nameof(DigimonName.Biyomon)]);
    }

    private static IElement GetRow(IRenderedComponent<EvolutionTree> sut, string label) =>
        sut.FindAll(".criteria tbody tr").Single(row => row.QuerySelector("th")!.TextContent == label);

    // Without the first one: those are the stats of the user.
    private static IEnumerable<string?> GetColumns(IRenderedComponent<EvolutionTree> sut, string selector) => sut.FindAll($".criteria thead th + {selector} [data-tip]").Select(column => column.GetAttribute("data-tip"));

    private static IEnumerable<string> GetNames(IRenderedComponent<EvolutionTree> sut, string selector) => sut.FindAll(selector).Select(element => element.TextContent);
}