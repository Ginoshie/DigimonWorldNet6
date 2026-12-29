using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class DigiRadarTabTests
{
    [TestCase(FocusNavigationDirection.Next)]
    [TestCase(FocusNavigationDirection.Previous)]
    public void Tab_ShouldSkipThePage_WhenItHasControls(FocusNavigationDirection direction)
    {
        // Arrange
        UiThread.Initialize();
        using FakeDisc disc = new();
        using DigiRadarViewModel viewModel = new();
        viewModel.OpenDisc(disc.Path);
        DigiRadarUserControl page = new() { DataContext = viewModel };
        TextBox before = new();
        TextBox after = new();
        StackPanel panel = new() { Children = { before, page, after } };
        using HwndSource source = new(new HwndSourceParameters("Tab") { WindowStyle = 0 }) { RootVisual = panel };
        panel.UpdateLayout();
        (TextBox start, TextBox end) = direction == FocusNavigationDirection.Next ? (before, after) : (after, before);

        // Act & Assert: without the setting it stops at a control of the page.
        KeyboardNavigation.SetTabNavigation(page, KeyboardNavigationMode.Continue);
        Move(start, direction);
        page.IsKeyboardFocusWithin.ShouldBeTrue();

        KeyboardNavigation.SetTabNavigation(page, KeyboardNavigation.GetTabNavigation(new DigiRadarUserControl()));
        Move(start, direction);
        end.IsKeyboardFocused.ShouldBeTrue();
    }

    private static void Move(UIElement start, FocusNavigationDirection direction)
    {
        Keyboard.Focus(start);
        start.MoveFocus(new TraversalRequest(direction));
    }
}