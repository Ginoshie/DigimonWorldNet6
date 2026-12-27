using Bunit;
using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Components;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Components;

[TestFixture]
public sealed class ReleaseTextTests : WebTestBase
{
    [TestCaseSource(typeof(ReleaseNotes), nameof(ReleaseNotes.Releases))]
    public void ReleaseText_ShouldOnlyGiveTheFeaturesABullet(Release release)
    {
        // Act
        IRenderedComponent<ReleaseText> sut = Context.Render<ReleaseText>(parameters => parameters.Add(text => text.Release, release));

        // Assert
        sut.FindAll("li").Select(feature => feature.TextContent).ShouldBe(release.Features);
        sut.FindAll("p").Select(text => text.TextContent).ShouldBe([release.Introduction, "Features:", .. release.Remarks]);
        Context.JSInterop.VerifyInvoke("centerText");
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