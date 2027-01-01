using Bunit;
using DigimonWorld.Frontend.Web;
using DigimonWorld.Frontend.Web.Components;
using DigimonWorld.Frontend.Web.Pages;
using Microsoft.JSInterop;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Pages;

[TestFixture]
public sealed class AboutTests : WebTestBase
{
    [Test]
    public void About_ShouldLinkToTheChannelOfTheMaker()
    {
        // Act
        IRenderedComponent<About> sut = Context.Render<About>();

        // Assert
        sut.Find(".about-links a").GetAttribute("href").ShouldBe("https://www.youtube.com/@ginoshie");
    }

    [Test]
    public void SendEmail_ShouldOpenAndCloseTheForm()
    {
        // Arrange
        IRenderedComponent<About> sut = Context.Render<About>();
        sut.FindAll("form").ShouldBeEmpty();

        // Act and assert
        sut.FindAll(".about-links button")[0].Click();
        sut.FindAll(".slide.open form").Count.ShouldBe(1);
        sut.FindAll(".about-links button")[0].GetAttribute("aria-expanded").ShouldBe("true");

        sut.FindAll(".about-links button")[0].Click();
        sut.FindAll(".slide.open").ShouldBeEmpty();
        sut.FindAll(".about-links button")[0].GetAttribute("aria-expanded").ShouldBe("false");
    }

    [Test]
    public void SendEmail_ShouldKeepTheMessage_WhenTheFormWasClosed()
    {
        // Arrange
        IRenderedComponent<About> sut = Context.Render<About>();
        sut.FindAll(".about-links button")[0].Click();
        sut.Find("textarea").Change("Hello");

        // Act
        sut.FindAll(".about-links button")[0].Click();
        sut.FindAll(".about-links button")[0].Click();

        // Assert
        sut.Find("textarea").GetAttribute("value").ShouldBe("Hello");
    }

    [Test]
    public async Task Form_ShouldCloseAndThank_AndBeEmptyTheNextTime_WhenTheMessageIsSent()
    {
        // Arrange
        IRenderedComponent<About> sut = Context.Render<About>();
        sut.FindAll(".about-links button")[0].Click();
        sut.Find("textarea").Change("Hello");

        // Act and assert
        await sut.InvokeAsync(sut.FindComponent<ContactForm>().Instance.OnSent.InvokeAsync);
        sut.FindAll(".slide.open").ShouldBeEmpty();
        sut.FindAll(".about-links button")[0].GetAttribute("aria-expanded").ShouldBe("false");
        sut.FindAll(".contact-result").Count.ShouldBe(1);

        sut.FindAll(".about-links button")[0].Click();
        sut.FindAll(".slide.open").Count.ShouldBe(1);
        sut.FindAll(".contact-result").ShouldBeEmpty();
        sut.Find("textarea").GetAttribute("value").ShouldBeNullOrEmpty();
    }

    [Test]
    public void CopyEmail_ShouldCopyTheAddress_AndTellIt()
    {
        // Arrange
        IRenderedComponent<About> sut = Context.Render<About>();

        // Act
        sut.FindAll(".about-links button")[1].Click();

        // Assert
        Context.JSInterop.Invocations["navigator.clipboard.writeText"].Single().Arguments[0].ShouldBe("ginoshie@gmail.com");
        sut.FindAll(".about-links button")[1].TextContent.ShouldBe("Copied");
    }

    [Test]
    public void CopyEmail_ShouldNotSayItIsCopied_WhenTheBrowserDoesNotAllowIt()
    {
        // Arrange
        Context.JSInterop.SetupVoid("navigator.clipboard.writeText", _ => true).SetException(new JSException("NotAllowedError"));
        IRenderedComponent<About> sut = Context.Render<About>();

        // Act
        sut.FindAll(".about-links button")[1].Click();

        // Assert
        sut.FindAll(".about-links button")[1].TextContent.ShouldBe("Copy e-mail");
    }

    [Test]
    public void About_ShouldShowTheVersion_AndHaveAButtonForEveryRelease_StartingWithTheLowest()
    {
        // Act
        IRenderedComponent<About> sut = Context.Render<About>();

        // Assert
        sut.FindAll(".about")[0].QuerySelectorAll("dd").Last().TextContent.ShouldBe(ReleaseNotes.CurrentVersion);
        sut.FindAll(".versions button").Select(button => button.TextContent).ShouldBe(ReleaseNotes.Releases.Select(release => release.Version).Reverse());
    }

    [Test]
    public void Version_ShouldOpenAndCloseItsReleaseNotes()
    {
        // Arrange
        IRenderedComponent<About> sut = Context.Render<About>();
        sut.FindAll(".slide.open").ShouldBeEmpty();

        // Act and assert
        for (int i = 0; i < ReleaseNotes.Releases.Count; i++)
        {
            sut.FindAll(".versions button")[i].Click();
            sut.FindAll(".versions button").Select(button => button.GetAttribute("aria-expanded") == "true").ToList().IndexOf(true).ShouldBe(i);
            sut.FindAll(".slide.open").Single().QuerySelector("h3")!.TextContent.ShouldBe(ReleaseNotes.Releases[^(i + 1)].Title);
        }

        sut.FindAll(".versions button").Last().Click();
        sut.FindAll(".slide.open").ShouldBeEmpty();
        sut.FindAll(".versions button[aria-expanded=true]").ShouldBeEmpty();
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