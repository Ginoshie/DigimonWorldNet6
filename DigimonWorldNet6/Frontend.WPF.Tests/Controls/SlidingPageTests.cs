using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.WPF.Controls;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Controls;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class SlidingPageTests
{
    private readonly Border _first = new() { Width = 200, Height = 100 };
    private readonly Border _second = new() { Width = 200, Height = 100 };

    private SlidingPage _sut = null!;
    private Window _window = null!;

    private ContentControl NewPage => _sut.Children.OfType<ContentControl>().Single();
    private Image OldPage => _sut.Children.OfType<Canvas>().Single().Children.OfType<Image>().Single();

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed.Medium;

        // Animations only run in a window that is open.
        _sut = new SlidingPage { Position = 1, Page = _first };
        _window = new Window
        {
            Content = _sut, SizeToContent = SizeToContent.WidthAndHeight, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Left = -8000, Top = 0,
            WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false
        };
        _window.Show();
        UiThread.ProcessQueue();
    }

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed.Medium;
        NewPage.Content = null;
        _window.Close();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [TestCase(2, 200)]
    [TestCase(0, -200)]
    public void Page_ShouldSlideIn_FromTheSideOfItsButton(int position, double start)
    {
        // Arrange
        Assume.That(SystemParameters.ClientAreaAnimation, "Windows shows animations");

        // Act
        _sut.Position = position;
        _sut.Page = _second;

        // Assert
        NewPage.Content.ShouldBe(_second);
        X(NewPage).ShouldBe(start);
        OldPage.Source.Width.ShouldBe(200, 1);
        X(OldPage).ShouldBe(0);
        UiThread.WaitUntil(() => OldPage.Source is null, "the old page is gone");
        X(NewPage).ShouldBe(0);
        X(OldPage).ShouldBe(-start);
    }

    [Test]
    public void Page_ShouldFinishItsSlideFirst_WhenOtherButtonsArePressed()
    {
        // Arrange
        Assume.That(SystemParameters.ClientAreaAnimation, "Windows shows animations");
        Border last = new() { Width = 200, Height = 100 };

        // Act
        _sut.Position = 2;
        _sut.Page = _second;
        UiThread.WaitUntil(() => X(NewPage) is > 0 and < 199, "the page is moving");
        double position = X(NewPage);
        _sut.Position = 3;
        _sut.Page = _first;
        _sut.Position = 0;
        _sut.Page = last;

        // Assert: the slide goes on, and only the last page follows, from its own side.
        NewPage.Content.ShouldBe(_second);
        X(NewPage).ShouldBeInRange(0, position);
        List<object> shown = [];
        UiThread.WaitUntil(() =>
        {
            shown.Add(NewPage.Content);
            return NewPage.Content == last;
        }, "the last page follows");
        X(NewPage).ShouldBeLessThan(0);
        shown.ShouldNotContain(_first);
        UiThread.WaitUntil(() => OldPage.Source is null, "the last page is there");
        X(NewPage).ShouldBe(0);
    }

    [Test]
    public void Page_ShouldStay_WhenItsButtonIsPressedAgainDuringTheSlide()
    {
        // Act
        _sut.Position = 2;
        _sut.Page = _second;
        _sut.Position = 1;
        _sut.Page = _first;
        _sut.Position = 2;
        _sut.Page = _second;

        // Assert
        UiThread.WaitUntil(() => OldPage.Source is null, "the old page is gone");
        NewPage.Content.ShouldBe(_second);
        X(NewPage).ShouldBe(0);
    }

    [Test]
    public void Page_ShouldSlideAsFastAsTheSetting_WhenItChanges()
    {
        // Arrange
        Assume.That(SystemParameters.ClientAreaAnimation, "Windows shows animations");

        // Act
        TimeSpan slow = Slide(SlideSpeed.Slow);
        TimeSpan medium = Slide(SlideSpeed.Medium);
        TimeSpan fast = Slide(SlideSpeed.Fast);

        // Assert
        slow.ShouldBeGreaterThan(medium);
        medium.ShouldBeGreaterThan(fast);

        TimeSpan Slide(SlideSpeed speed)
        {
            UserConfigurationManager.GeneralConfig.SlideSpeed = speed;
            Stopwatch clock = Stopwatch.StartNew();
            _sut.Page = _sut.Page == _first ? _second : _first;
            UiThread.WaitUntil(() => OldPage.Source is null, "the old page is gone");

            return clock.Elapsed;
        }
    }

    [Test]
    public void Page_ShouldNotSlide_WhenTheSettingIsInstant()
    {
        // Arrange
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed.Instant;

        // Act
        _sut.Position = 2;
        _sut.Page = _second;

        // Assert
        NewPage.Content.ShouldBe(_second);
        OldPage.Source.ShouldBeNull();
        X(NewPage).ShouldBe(0);
    }

    [Test]
    public void Page_ShouldTellWhenItIsShown_AndCutOffWhatIsOutside()
    {
        // Arrange
        List<FrameworkElement?> shown = [];
        _sut.PageShown += shown.Add;

        // Act
        _sut.Position = 2;
        _sut.Page = _second;
        UiThread.WaitUntil(() => OldPage.Source is null, "the old page is gone");
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed.Instant;
        _sut.Page = _first;

        // Assert
        shown.ShouldBe([_second, _first]);
        _sut.ClipToBounds.ShouldBeTrue();
        NewPage.Focusable.ShouldBeFalse();
        OldPage.IsHitTestVisible.ShouldBeFalse();
    }

    [Test]
    public void Page_ShouldSlideOutAsAPictureOfItself_EveryTime()
    {
        // Arrange
        Assume.That(SystemParameters.ClientAreaAnimation, "Windows shows animations");
        _first.Background = Brushes.Red;
        _second.Background = Brushes.Blue;
        _window.UpdateLayout();

        foreach ((Border next, Color old) in new[] { (_second, Colors.Red), (_first, Colors.Blue) })
        {
            // Act
            _sut.Position++;
            _sut.Page = next;

            // Assert
            X(OldPage).ShouldBe(0);
            RenderTargetBitmap picture = (RenderTargetBitmap)OldPage.Source;
            byte[] pixel = new byte[4];
            picture.CopyPixels(new Int32Rect(picture.PixelWidth / 2, picture.PixelHeight / 2, 1, 1), pixel, 4, 0);
            Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]).ShouldBe(old);
            picture.Height.ShouldBe(100, 1);
            UiThread.WaitUntil(() => OldPage.Source is null, "the old page is gone");
        }
    }

    private static double X(UIElement element) => ((TranslateTransform)element.RenderTransform).X;
}