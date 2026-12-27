using Bunit;
using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class AboutTests : WebTestBase
{
    [Test]
    public void About_ShouldLinkToTheMaker()
    {
        // Act
        IRenderedComponent<About> sut = Context.Render<About>();

        // Assert
        sut.FindAll(".about-links a").Select(link => link.GetAttribute("href"))
           .ShouldBe(["mailto:ginoshie@gmail.com", "https://www.youtube.com/@ginoshie"]);
    }

    [Test]
    public void About_ShouldShowTheVersion_AndLinkToTheNotesOfEveryRelease()
    {
        // Act
        IRenderedComponent<About> sut = Context.Render<About>();

        // Assert
        sut.FindAll(".about")[0].QuerySelectorAll("dd").Last().TextContent.ShouldBe(ReleaseNotes.CurrentVersion);
        sut.FindAll(".versions a").Select(link => link.TextContent).ShouldBe(ReleaseNotes.Releases.Select(release => release.Version));
        sut.FindAll(".versions a").Last().GetAttribute("href").ShouldBe("release-notes/1-0-0");
    }

    [Test]
    public void About_ShouldOnlyCreditWhatTheWebsiteHas()
    {
        // Act
        IRenderedComponent<About> sut = Context.Render<About>();

        // Assert
        sut.FindAll(".about")[1].QuerySelectorAll("dd").Select(name => name.TextContent)
           .ShouldBe(["Harceru", "Rommstar", "www.digimon.fandom.com", "@placebo_yue", "www.grindosaur.com"]);
    }
}