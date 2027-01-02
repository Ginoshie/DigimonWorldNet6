using Bunit;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class CalculatorTests : WebTestBase
{
    [Test]
    public void Render_ShouldShowTheDigimonWithoutAResult_BeforeCalculating()
    {
        // Act
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();

        // Assert
        sut.FindAll(".result img").Select(image => image.GetAttribute("alt")).ShouldBe(["Agumon"]);
        sut.FindAll(".narrator img.flipped").ShouldBeEmpty();
        sut.Find(".speech").TextContent.ShouldContain("Well hello there!");
    }

    [Test]
    public void Calculate_ShouldShowTheEvolutionAndTurnJijimon_WhenClicked()
    {
        // Arrange
        Data.Digimon = DigimonName.Botamon;
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();

        // Act
        sut.Find(".calculate").Click();

        // Assert
        sut.FindAll(".result img").Select(image => image.GetAttribute("alt")).ShouldBe(["Botamon", "Koromon"]);
        sut.Find(".result .bevel:last-child img").GetAttribute("src").ShouldBe("Images/Web/Digimon/Koromon.webp");
        sut.FindAll(".narrator img.flipped").Count.ShouldBe(1);
        sut.Find(".speech").TextContent.ShouldContain("Koromon");
        sut.Find(".speech").TextContent.ShouldNotContain(JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord);
    }

    [Test]
    public void Calculate_ShouldShowNoImage_WhenTheDigimonIsAnUltimate()
    {
        // Arrange
        Data.Digimon = DigimonName.MetalGreymon;
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();

        // Act
        sut.Find(".calculate").Click();

        // Assert
        sut.FindAll(".result img").Select(image => image.GetAttribute("alt")).ShouldBe(["MetalGreymon"]);
        sut.Find(".speech").TextContent.ShouldNotContain("Well hello there!");
    }

    [Test]
    public void RepeatButton_ShouldShowTheIntroductionAndKeepTheResult_WhenClicked()
    {
        // Arrange
        Data.Digimon = DigimonName.Botamon;
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();
        sut.FindAll(".repeat").ShouldBeEmpty();
        sut.Find(".calculate").Click();

        // Act
        sut.Find(".repeat").Click();

        // Assert
        sut.Find(".speech").TextContent.ShouldContain("Well hello there!");
        sut.FindAll(".result img").Count.ShouldBe(2);
        sut.FindAll(".repeat").ShouldBeEmpty();
    }

    [Test]
    public void Result_ShouldDisappear_WhenTheDataChanges()
    {
        // Arrange
        Data.Digimon = DigimonName.Botamon;
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();
        sut.Find(".calculate").Click();

        // Act
        sut.Find("input[aria-label=HP]").Focus();
        sut.Find("input[aria-label=HP]").Input("500");
        sut.Find("input[aria-label=HP]").Blur();

        // Assert
        sut.FindAll(".result img").Count.ShouldBe(1);
        sut.FindAll(".narrator img.flipped").ShouldBeEmpty();
        sut.Find(".speech").TextContent.ShouldContain("Well hello there!");
    }

    [Test]
    public async Task Render_ShouldShowTheDigimonOfTheNewVersion_WhenTheVersionChanges()
    {
        // Arrange
        IRenderedComponent<Calculator> sut = Context.Render<Calculator>();
        sut.FindAll("[data-tip=Machinedramon]").ShouldBeEmpty();

        // Act
        await sut.InvokeAsync(() => SetVersionAsync(Context, GameVariant.Vice));

        // Assert
        sut.FindAll("[data-tip=Machinedramon]").Count.ShouldBe(1);
        sut.FindAll("option[value=Machinedramon]").Count.ShouldBe(1);
    }
}