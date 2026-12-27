using Bunit;
using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.Web.Tests.Layout;

[TestFixture]
public sealed class MainLayoutTests : WebTestBase
{
    [TestCase("", "Evolution Calculator")]
    [TestCase("evolutions", "Evolution Tree")]
    [TestCase("wiki", "Digi-Wiki")]
    [TestCase("wiki/weight", "Weight")]
    [TestCase("wiki/nothing", "Digi-Wiki")]
    [TestCase("about", "About & Credits")]
    [TestCase("release-notes/1-0-0", "Release notes")]
    [TestCase("nothing", "Not found")]
    public void App_ShouldShowThePageOfTheAddress(string address, string expectedTitle)
    {
        // Arrange
        Context.Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        // Act
        IRenderedComponent<App> sut = Context.Render<App>();

        // Assert
        sut.Find("main h1").TextContent.ShouldBe(expectedTitle);
    }

    [Test]
    public void Layout_ShouldShowTheContent()
    {
        // Act
        IRenderedComponent<MainLayout> sut = Context.Render<MainLayout>(parameters => parameters.Add(layout => layout.Body, "<p>content</p>"));

        // Assert
        sut.Find("main").InnerHtml.Trim().ShouldBe("<p>content</p>");
    }

    [Test]
    public void Menu_ShouldHaveAnIconAndANameForEveryPage()
    {
        // Act
        IRenderedComponent<MainLayout> sut = Context.Render<MainLayout>();

        // Assert
        sut.FindAll("nav a").Select(link => link.TextContent).ShouldBe(["Evolution Calculator", "Evolution Tree", "Digi-Wiki", "About & Credits"]);
        sut.FindAll("nav a .menu-icon").Count.ShouldBe(4);
    }

    [TestCase("Original", GameVariant.Original)]
    [TestCase("Vice", GameVariant.Vice)]
    [TestCase("Vice + Myotismon", GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase("Vice + Panjyamon", GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase("Vice + both patches", GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void GameVersionPicker_ShouldPassTheVersionToTheEngineAndTheBrowser_WhenPicked(string name, GameVariant expected)
    {
        // Arrange
        IRenderedComponent<MainLayout> sut = Context.Render<MainLayout>();
        string value = sut.FindAll(".game-version option").Single(option => option.TextContent == name).GetAttribute("value")!;

        // Act
        sut.Find(".game-version select").Change(value);

        // Assert
        Data.GameVariant.ShouldBe(expected);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(expected);
        GetSavedData().GameVariant.ShouldBe(expected);
    }
}