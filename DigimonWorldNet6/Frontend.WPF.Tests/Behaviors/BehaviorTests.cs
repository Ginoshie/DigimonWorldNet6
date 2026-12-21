using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using DigimonWorld.Frontend.WPF.Behaviors;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using Microsoft.Xaml.Behaviors;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Behaviors;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class BehaviorTests
{
    private int _ram;
    private NumericMemoryValueViewModel _stat = null!;
    private TextBox _textBox = null!;
    private Grid _root = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = 5;
        _stat = new NumericMemoryValueViewModel("Stat", () => _ram, value => _ram = value);
        _textBox = new TextBox();
        _root = new Grid { DataContext = new Section(_stat), Children = { _textBox } };
        _textBox.SetBinding(TextBox.TextProperty, new Binding("Stat.Value") { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
        UiThread.ProcessQueue();
        _textBox.Text.ShouldBe("5");
    }

    [Test]
    public void DefaultValueZero_ShouldClearZeroOnFocusAndRestoreIt_WhenLeftEmpty()
    {
        // Arrange
        TextBox textBox = new() { Text = "0" };
        Interaction.GetBehaviors(textBox).Add(new DefaultValueZeroTextBoxBehavior());

        // Act & Assert
        Focus(textBox);
        textBox.Text.ShouldBeEmpty();

        Blur(textBox);
        textBox.Text.ShouldBe("0");

        textBox.Text = "12";
        Focus(textBox);
        textBox.Text.ShouldBe("12");
    }

    [Test]
    public void LockOnRightClick_ShouldToggleLockAndHighlight_WhenTextBoxIsRightClicked()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());

        // Act & Assert
        RightClick(_textBox);
        _stat.IsLocked.ShouldBeTrue();
        LockState.GetIsLocked(_textBox).ShouldBeTrue();

        RightClick(_textBox);
        _stat.IsLocked.ShouldBeFalse();
        LockState.GetIsLocked(_textBox).ShouldBeFalse();
    }

    [Test]
    public void LockOnRightClick_ShouldDoNothing_WhenTextBoxIsDisabled()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        _textBox.IsEnabled = false;

        // Act
        RightClick(_textBox);

        // Assert
        _stat.IsLocked.ShouldBeFalse();
        LockState.GetIsLocked(_textBox).ShouldBeFalse();
    }

    [Test]
    public void LockOnRightClick_ShouldDoNothing_WhenBackgroundIsRightClicked()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());

        // Act
        RightClick(_root);

        // Assert
        _stat.IsLocked.ShouldBeFalse();
    }

    [Test]
    public void SuspendRefresh_ShouldKeepTypedText_WhileTextBoxHasFocus()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());

        // Act & Assert
        Focus(_textBox);
        _textBox.Text = "77";
        _ram = 6;
        _stat.Refresh();
        _textBox.Text.ShouldBe("77");

        Blur(_textBox);
        _stat.IsEditing.ShouldBeFalse();
    }

    [Test]
    public void SuspendRefresh_ShouldRestoreGameValue_WhenLeftEmpty()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());

        // Act
        Focus(_textBox);
        _textBox.Text = string.Empty;
        Blur(_textBox);

        // Assert
        _textBox.Text.ShouldBe("5");
        _stat.IsEditing.ShouldBeFalse();
        _ram.ShouldBe(5);
    }

    [Test]
    public void ContextMenuDisabled_ShouldReplaceDefaultMenuAndUndoIt_WhenToggled()
    {
        // Act & Assert
        ContextMenuBehavior.SetIsDisabled(_textBox, true);
        _textBox.ContextMenu.ShouldNotBeNull().Items.Count.ShouldBe(0);

        ContextMenuBehavior.SetIsDisabled(_textBox, false);
        _textBox.ReadLocalValue(FrameworkElement.ContextMenuProperty).ShouldBe(DependencyProperty.UnsetValue);
    }

    private static void Focus(UIElement element) => element.RaiseEvent(new RoutedEventArgs(UIElement.GotFocusEvent, element));

    private static void Blur(UIElement element) => element.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, element));

    private static void RightClick(UIElement element) => element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = Mouse.MouseUpEvent });

    private sealed record Section(NumericMemoryValueViewModel Stat);
}