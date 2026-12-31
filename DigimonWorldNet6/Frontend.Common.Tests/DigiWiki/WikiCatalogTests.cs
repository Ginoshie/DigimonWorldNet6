using DigimonWorld.Frontend.Common.DigiWiki;
using DigimonWorld.Frontend.Common.Services;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Common.Tests.DigiWiki;

[TestFixture]
public sealed class WikiCatalogTests
{
    // In exact case, which Windows itself would not notice but a web server does.
    private static readonly HashSet<string> _images = FindImages();

    [Test]
    public void Topics_ShouldHaveUniqueSlugsAndText()
    {
        // Assert
        WikiCatalog.Topics.Count.ShouldBe(20);
        WikiCatalog.Topics.Select(topic => topic.Slug).ShouldBeUnique();
        WikiCatalog.Topics.ShouldAllBe(topic => topic.WikiText.Length > 0 && topic.Images.Length > 0 && topic.Links.Length > 0);
        WikiCatalog.Topics.SelectMany(topic => topic.Links).ShouldAllBe(link => link.Url.StartsWith("https://"));
    }

    [Test]
    public void Images_ShouldExist_WithTheSameCasing()
    {
        // Act
        IEnumerable<string> used = WikiCatalog.Topics.SelectMany(topic => topic.Images).SelectMany(image => new[] { image.Path, image.SecondFrame }).OfType<string>()
            .Concat(WikiCatalog.Topics.Select(topic => topic.Icon))
            .Concat(WikiCatalog.Chapters.Select(chapter => chapter.Icon));

        // Assert
        used.Where(path => !_images.Contains(path)).ShouldBeEmpty();
    }

    [Test]
    public void DigimonImages_ShouldExist_ForEveryDigimon()
    {
        // Assert
        Enum.GetNames<DigimonName>().Where(name => name != nameof(DigimonName.None) && !_images.Contains(ImagePath.DigimonIcon(name))).ShouldBeEmpty();
        Enum.GetNames<DigimonName>().Where(name => name != nameof(DigimonName.None) && !_images.Contains(ImagePath.DigimonArt(name))).ShouldBeEmpty();
    }

    private static HashSet<string> FindImages()
    {
        string project = Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "Frontend.Common"));

        return Directory.EnumerateFiles(Path.Combine(project, "Images"), "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(project, file).Replace('\\', '/'))
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>People have links to these pages, so a changed name breaks them.</summary>
    [Test]
    public void Topics_ShouldKeepTheirAddress()
    {
        // Assert
        WikiCatalog.Topics.Select(topic => topic.Slug).ShouldBe(
        [
            "praising", "scolding", "food", "weight", "poop", "lifespan", "tiredness", "sleep", "area-preference", "hungry", "poopy", "tired", "sleepy", "butterfly-flower", "injured", "sick", "normal-attack", "finisher", "finisher-formula", "specialty"
        ]);
    }

    [Test]
    public void Images_ShouldTellWhatTheyShow_ForSomeoneWhoCannotSeeThem()
    {
        // Assert
        WikiCatalog.Topics.SelectMany(topic => topic.Images).ShouldAllBe(image => image.Alt.Length > 2);
    }
}