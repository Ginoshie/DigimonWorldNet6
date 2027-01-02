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
    public void ReleaseText_ShouldShowEverySectionWithItsChanges(Release release)
    {
        // Arrange
        string[] titles = [.. release.Sections.Where(section => section.Title != null).Select(section => section.Title!), "Comments and suggestions"];
        string[] changes = release.Sections.SelectMany(section => section.Changes).Select(change => change.Name == null ? change.Text : $"{change.Name}: {change.Text}").ToArray();

        // Act
        IRenderedComponent<ReleaseText> sut = Context.Render<ReleaseText>(parameters => parameters.Add(text => text.Release, release));

        // Assert
        sut.Find("h3").TextContent.ShouldBe(release.Title);
        sut.FindAll("h4").Select(title => title.TextContent).ShouldBe(titles);
        sut.FindAll("li").Select(change => string.Join(' ', change.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries))).ShouldBe(changes);
        Context.JSInterop.VerifyInvoke("centerText");
    }

    [TestCaseSource(typeof(ReleaseNotes), nameof(ReleaseNotes.Releases))]
    public void ReleaseText_ShouldLinkToItsDiscussionAndTheIdeas(Release release)
    {
        // Act
        IRenderedComponent<ReleaseText> sut = Context.Render<ReleaseText>(parameters => parameters.Add(text => text.Release, release));

        // Assert
        sut.FindAll("a").Select(link => link.GetAttribute("href")).ShouldBe(
        [
            $"https://github.com/Ginoshie/DigimonWorldNet6/discussions/{release.Discussion}",
            "https://github.com/Ginoshie/DigimonWorldNet6/discussions/4"
        ]);
    }

    [Test]
    public void Releases_ShouldEachHaveTheirOwnDiscussion()
    {
        // Act
        int[] discussions = ReleaseNotes.Releases.Select(release => release.Discussion).ToArray();

        // Assert
        discussions.ShouldAllBe(number => number > 0);
        discussions.ShouldBeUnique();
        discussions.ShouldNotContain(ReleaseNotes.IDEAS_DISCUSSION);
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