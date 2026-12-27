using Bunit;
using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class ReleasePageTests : WebTestBase
{
    [Test]
    public void ReleasePage_ShouldOnlyGiveTheFeaturesABullet_ForEveryRelease()
    {
        foreach (Release release in ReleaseNotes.Releases)
        {
            // Act
            IRenderedComponent<ReleasePage> sut = Context.Render<ReleasePage>(parameters => parameters.Add(page => page.Slug, release.Slug));

            // Assert
            sut.Find("h2").TextContent.ShouldBe(release.Version);
            Context.JSInterop.VerifyInvoke("centerText", Array.IndexOf([.. ReleaseNotes.Releases], release) + 1);
            sut.FindAll("li").Select(feature => feature.TextContent).ShouldBe(release.Features);
            sut.FindAll(".release-text p").Select(text => text.TextContent).ShouldBe([release.Introduction, "Features:", .. release.Remarks]);
        }
    }

    [Test]
    public void ReleasePage_ShouldTellIt_WhenTheVersionDoesNotExist()
    {
        // Act
        IRenderedComponent<ReleasePage> sut = Context.Render<ReleasePage>(parameters => parameters.Add(page => page.Slug, "0-0-0"));

        // Assert
        sut.Find("p").TextContent.ShouldBe("There is no such version.");
        sut.Find("a").GetAttribute("href").ShouldBe("about");
    }

    [Test]
    public void Releases_ShouldHaveTheNewestOnTop()
    {
        // Act
        Version[] versions = ReleaseNotes.Releases.Select(release => Version.Parse(release.Version)).ToArray();

        // Assert
        versions.ShouldBe(versions.OrderDescending());
        versions.ShouldBeUnique();
    }
}