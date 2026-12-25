using Bunit;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class NotFoundTests : WebTestBase
{
    [Test]
    public void NotFound_ShouldLetNanimonTellIt_WithoutAVisibleTitle()
    {
        // Act
        IRenderedComponent<NotFound> sut = Context.Render<NotFound>();

        // Assert
        sut.Find("h1").ClassList.ShouldContain("visually-hidden");
        sut.Find(".narrator img").GetAttribute("src").ShouldBe("Images/Web/Digimon/Nanimon-poop.webp");
        sut.Find(".speech strong").TextContent.ShouldBe("Nanimon");
        sut.Find(".speech p").TextContent.ShouldContain("This page doesn't exist!");
    }
}