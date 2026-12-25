using Bunit;
using DigimonWorld.Frontend.Common.DigiWiki;
using DigimonWorld.Frontend.Web.Pages;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class WikiTests : WebTestBase
{
    private static IEnumerable<string> Slugs() => WikiCatalog.Topics.Select(topic => topic.Slug);

    [Test]
    public void Wiki_ShouldLinkToEveryTopicOnce_BelowTheHeaderOfItsChapter()
    {
        // Act
        IRenderedComponent<Wiki> sut = Context.Render<Wiki>();

        // Assert
        sut.FindAll(".topics h3").Select(header => header.TextContent.Trim()).ShouldBe(WikiCatalog.Chapters.Select(chapter => chapter.Title));
        sut.FindAll(".topics section").Select(section => section.QuerySelectorAll("a").Length).ShouldBe(WikiCatalog.Chapters.Select(chapter => WikiCatalog.Topics.Count(topic => topic.Chapter == chapter.Chapter)));
        sut.FindAll(".topics a").Select(link => link.GetAttribute("href")).ShouldBe(Slugs().Select(slug => $"wiki/{slug}"), ignoreOrder: true);
    }

    [TestCaseSource(nameof(Slugs))]
    public void WikiArticle_ShouldShowTextImagesAndLinks_ForEveryTopic(string slug)
    {
        // Arrange
        WikiTopic topic = WikiCatalog.Topics.Single(topic => topic.Slug == slug);

        // Act
        IRenderedComponent<WikiArticle> sut = RenderArticle(slug);

        // Assert
        sut.Find("h1").TextContent.ShouldBe(topic.Title);
        sut.Find("article .speech p").TextContent.ShouldBe(topic.WikiText);
        sut.FindAll(".pictures img:not(.second-frame)").Select(image => image.GetAttribute("src")).ShouldBe(topic.Images.Select(image => image.Path), ignoreOrder: true);
        sut.FindAll(".pictures .wide img:not(.second-frame)").Select(image => image.GetAttribute("src")).ShouldBe(topic.Images.Where(image => image.IsWide).Select(image => image.Path), ignoreOrder: true);
        sut.FindAll(".links a").Select(link => link.GetAttribute("href")).ShouldBe(topic.Links.Select(link => link.Url));
    }

    [TestCaseSource(nameof(Slugs))]
    public void Pictures_ShouldLetShellmonTellAboutThem_OnlyWhenClicked(string slug)
    {
        // Arrange
        string[] texts = WikiCatalog.Topics.Single(topic => topic.Slug == slug).Images.Select(image => image.Text).Distinct().ToArray();
        IRenderedComponent<WikiArticle> sut = RenderArticle(slug);
        string page = sut.Find("article").TextContent;
        List<string> told = [];

        // Act
        for (int i = 0; i < texts.Length; i++)
        {
            sut.FindAll(".pictures button")[i].Click();
            told.Add(sut.Find(".speech p").TextContent);
        }

        // Assert
        texts.Where(page.Contains).ShouldBeEmpty();
        told.ShouldBe(texts);
    }

    [TestCaseSource(nameof(Slugs))]
    public void Shellmon_ShouldTellTheShellFacts_WhenClickedAndTheTopicHasThem(string slug)
    {
        // Arrange
        WikiTopic topic = WikiCatalog.Topics.Single(topic => topic.Slug == slug);
        IRenderedComponent<WikiArticle> sut = RenderArticle(slug);
        string page = sut.Find("article").TextContent;

        // Act
        sut.FindAll(".narrator > .secret").SingleOrDefault()?.Click();

        // Assert
        page.ShouldNotContain("Shell Fact");
        sut.Find(".speech p").TextContent.ShouldBe(topic.ShellFacts.Length > 0 ? topic.ShellFacts : topic.WikiText);
    }

    [Test]
    public void Picture_ShouldScrollToShellmon_WhenClicked()
    {
        // Arrange
        IRenderedComponent<WikiArticle> sut = RenderArticle("weight");

        // Act
        sut.Find(".pictures button").Click();

        // Assert
        Context.JSInterop.Invocations["glideTo"].Count.ShouldBe(1);
    }

    [Test]
    public void BookButton_ShouldBringBackTheTopic_AndOnlyBeThereWhenShellmonToldSomethingElse()
    {
        // Arrange
        IRenderedComponent<WikiArticle> sut = RenderArticle("weight");
        int before = sut.FindAll(".repeat").Count;

        // Act
        sut.Find(".narrator .secret").Click();
        sut.Find(".repeat").Click();

        // Assert
        before.ShouldBe(0);
        sut.FindAll(".repeat").ShouldBeEmpty();
        sut.Find(".speech p").TextContent.ShouldBe(WikiCatalog.Topics.Single(topic => topic.Slug == "weight").WikiText);
    }

    [Test]
    public void Items_ShouldLetShellmonTellAboutIt_AndGoBackToTheTopicWhenClickedAgain()
    {
        // Arrange
        IRenderedComponent<WikiArticle> sut = RenderArticle("weight");

        // Act
        sut.Find(".items button[data-tip=Steak]").Click();
        string told = sut.Find(".speech p").TextContent;
        int pressed = sut.FindAll(".items button[aria-pressed=true]").Count;
        sut.Find(".items button[data-tip=Steak]").Click();

        // Assert
        told.ShouldBe(WikiCatalog.Topics.Single(topic => topic.Slug == "weight").Images.Single(image => image.Alt == "Steak").Text);
        pressed.ShouldBe(1);
        sut.FindAll(".items button[aria-pressed=true]").ShouldBeEmpty();
        sut.Find(".speech p").TextContent.ShouldBe(WikiCatalog.Topics.Single(topic => topic.Slug == "weight").WikiText);
    }

    [Test]
    public void TextBox_ShouldReserveRoomForEveryTopic_AndShowOnlyItsOwnText()
    {
        // Act
        IRenderedComponent<WikiArticle> sut = RenderArticle("weight");

        // Assert
        sut.FindAll(".reserved p").Select(text => text.TextContent).ShouldBe(WikiCatalog.Topics.Select(topic => topic.WikiText));
        sut.Find(".reserved").GetAttribute("aria-hidden").ShouldBe("true");
        sut.FindAll(".speech > div:not(.reserved) p").Single().TextContent.ShouldBe(WikiCatalog.Topics.Single(topic => topic.Slug == "weight").WikiText);
    }

    [Test]
    public void Pager_ShouldVisitEveryTopicInOrder_WhenFollowingNext()
    {
        // Arrange
        List<string> visited = [];
        string? slug = Slugs().First();

        // Act
        while (slug is not null)
        {
            visited.Add(slug);
            slug = RenderArticle(slug).FindAll(".pager .next").SingleOrDefault()?.GetAttribute("href")!["wiki/".Length..];
        }

        // Assert
        visited.ShouldBe(Slugs());
    }

    [Test]
    public void Pager_ShouldOnlyGoToThePreviousAndAllTopics_WhenTheTopicIsTheLast()
    {
        // Act
        IRenderedComponent<WikiArticle> sut = RenderArticle(Slugs().Last());

        // Assert
        sut.FindAll(".pager a").Select(link => link.GetAttribute("href")).ShouldBe([$"wiki/{Slugs().ElementAt(Slugs().Count() - 2)}", "wiki"]);
    }

    [Test]
    public void WikiArticle_ShouldShowTheNewTopic_WhenTheAddressChanges()
    {
        // Arrange
        IRenderedComponent<WikiArticle> sut = RenderArticle(Slugs().First());

        // Act
        sut.Render(parameters => parameters.Add(article => article.Slug, Slugs().Last()));

        // Assert
        sut.Find("h1").TextContent.ShouldBe(WikiCatalog.Topics.Last().Title);
    }

    [Test]
    public void WikiArticle_ShouldLinkBackToAllTopics_WhenTheTopicDoesNotExist()
    {
        // Act
        IRenderedComponent<WikiArticle> sut = RenderArticle("nothing");

        // Assert
        sut.FindAll("article").ShouldBeEmpty();
        sut.Find("a.button").GetAttribute("href").ShouldBe("wiki");
    }

    private IRenderedComponent<WikiArticle> RenderArticle(string slug) =>
        Context.Render<WikiArticle>(parameters => parameters.Add(article => article.Slug, slug));
}