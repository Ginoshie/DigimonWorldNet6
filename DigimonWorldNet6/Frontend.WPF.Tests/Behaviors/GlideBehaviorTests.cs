using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.WPF.Behaviors;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Behaviors;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class GlideBehaviorTests
{
    private Border _element = null!;
    private Window _window = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();

        // Animations only run in a window that is open.
        _element = new Border { Width = 10, Height = 10 };
        _window = new Window { Content = new Canvas { Children = { _element } }, Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        _window.Show();
    }

    [TearDown]
    public void TearDown()
    {
        _window.Close();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void Left_ShouldGlideToANearbyPlace_AndJumpToAFarOne()
    {
        // Act & Assert: a new element starts at its place.
        GlideBehavior.SetLeft(_element, 100);
        Canvas.GetLeft(_element).ShouldBe(100);

        GlideBehavior.SetLeft(_element, 110);
        Canvas.GetLeft(_element).ShouldBeLessThan(110);
        UiThread.WaitUntil(() => Math.Abs(Canvas.GetLeft(_element) - 110) < 0.001, "the element arrives");

        GlideBehavior.SetLeft(_element, 400);
        Canvas.GetLeft(_element).ShouldBe(400);
    }
}