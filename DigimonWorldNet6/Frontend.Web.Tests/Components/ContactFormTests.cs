using System.Net;
using System.Web;
using AngleSharp.Dom;
using Bunit;
using DigimonWorld.Frontend.Web.Components;
using DigimonWorld.Frontend.Web.Services;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Web.Tests.Components;

[TestFixture]
public sealed class ContactFormTests : WebTestBase
{
    private int _timesSent;

    [SetUp]
    public void SetUp()
    {
        _timesSent = 0;
        Context.JSInterop.Setup<bool>("captcha.show", _ => true).SetResult(true);
        Context.JSInterop.Setup<string?>("captcha.takeAnswer").SetResult("checked");
    }

    [TearDown]
    public void TearDown() => ContactService.Client = new HttpClient();

    [Test]
    public void Send_ShouldSendTheMessage_AndTellIt()
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("input[type=text]").Change("Tai");
        sut.Find("input[type=email]").Change("tai@example.com");
        sut.Find("textarea").Change(" Nice & useful ");

        // Act
        sut.Find("form").Submit();

        // Assert
        sut.WaitForAssertion(() => _timesSent.ShouldBe(1));

        System.Collections.Specialized.NameValueCollection sent = HttpUtility.ParseQueryString(handler.Sent.Single());
        sent["name"].ShouldBe("Tai");
        sent["email"].ShouldBe("tai@example.com");
        sent["message"].ShouldBe("Nice & useful");
        sent["check"].ShouldBe("checked");
        handler.Address.ShouldBe(new Uri("https://localhost/api/contact"));
    }

    [Test]
    public void Send_ShouldWork_WithOnlyAMessage()
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change("Hello");

        // Act
        sut.Find("form").Submit();

        // Assert
        sut.WaitForAssertion(() => _timesSent.ShouldBe(1));
        HttpUtility.ParseQueryString(handler.Sent.Single())["message"].ShouldBe("Hello");
    }

    [TestCase(HttpStatusCode.TooManyRequests)]
    [TestCase(null)]
    public void Send_ShouldKeepTheMessage_WhenItFails(HttpStatusCode? answer)
    {
        // Arrange
        UseAnswer(answer);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change("Hello");

        // Act
        sut.Find("form").Submit();

        // Assert
        IElement error = sut.WaitForElement("[role=alert]");
        error.QuerySelector("a")!.GetAttribute("href").ShouldBe("mailto:ginoshie@gmail.com");
        sut.Find("textarea").GetAttribute("value").ShouldBe("Hello");
        sut.Find("button").HasAttribute("disabled").ShouldBeFalse();
        _timesSent.ShouldBe(0);
    }

    [TestCase("test")]
    [TestCase("test@sdf")]
    [TestCase("test@sdf.")]
    [TestCase("a@example.com, b@example.com")]
    public void Send_ShouldAskForAFullAddress_UntilItIsOne(string email)
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change("Hello");
        sut.Find("input[type=email]").Change(email);
        sut.FindAll("[role=alert]").ShouldBeEmpty();

        // Act and assert
        sut.Find("form").Submit();
        sut.Find("[role=alert]").TextContent.ShouldBe("Fill in a full address, like name@example.com, or leave it empty.");
        handler.Sent.ShouldBeEmpty();
        _timesSent.ShouldBe(0);

        sut.Find("input[type=email]").Change("test@sdf.nl");
        sut.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Send_ShouldAskForAMessage_WhenThereIsNone(string message)
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change(message);

        // Act
        sut.Find("form").Submit();

        // Assert
        sut.Find("[role=alert]").TextContent.ShouldBe("Write a message first.");
        handler.Sent.ShouldBeEmpty();
        _timesSent.ShouldBe(0);
    }

    [Test]
    public void Send_ShouldSendNothing_WhenTheCheckIsNotDone()
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        Context.JSInterop.Setup<string?>("captcha.takeAnswer").SetResult(string.Empty);
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change("Hello");

        // Act
        sut.Find("form").Submit();

        // Assert
        sut.WaitForElement("[role=alert]").TextContent.ShouldBe("The bot check is not done yet. Do it above, or try again in a moment.");
        handler.Sent.ShouldBeEmpty();
        _timesSent.ShouldBe(0);
    }

    [Test]
    public void Render_ShouldGiveTheAddress_WhenTheCheckCannotLoad()
    {
        // Arrange
        FakeHandler handler = UseAnswer(HttpStatusCode.OK);
        Context.JSInterop.Setup<bool>("captcha.show", _ => true).SetResult(false);

        // Act
        IRenderedComponent<ContactForm> sut = RenderForm();
        sut.Find("textarea").Change("Hello");
        sut.Find("form").Submit();

        // Assert
        sut.WaitForElement("[role=alert] a").GetAttribute("href").ShouldBe("mailto:ginoshie@gmail.com");
        handler.Sent.ShouldBeEmpty();
        _timesSent.ShouldBe(0);
    }

    private IRenderedComponent<ContactForm> RenderForm() =>
        Context.Render<ContactForm>(parameters => parameters.Add(form => form.OnSent, () => _timesSent++));

    private static FakeHandler UseAnswer(HttpStatusCode? answer)
    {
        FakeHandler handler = new(answer);
        ContactService.Client = new HttpClient(handler) { BaseAddress = new Uri("https://localhost") };

        return handler;
    }

    /// <summary>Without an answer there is no connection.</summary>
    private sealed class FakeHandler(HttpStatusCode? answer) : HttpMessageHandler
    {
        public List<string> Sent { get; } = [];

        public Uri? Address { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Address = request.RequestUri;
            Sent.Add(await request.Content!.ReadAsStringAsync(cancellationToken));

            return answer is null ? throw new HttpRequestException() : new HttpResponseMessage(answer.Value);
        }
    }
}