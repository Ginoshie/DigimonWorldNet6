using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.Behaviors;
using DigimonWorld.Frontend.WPF.Validation;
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
        _root = new Grid { DataContext = _stat, Children = { _textBox } };
        _textBox.SetBinding(TextBox.TextProperty, new Binding(nameof(NumericMemoryValueViewModel.Value)) { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
        UiThread.ProcessQueue();
        _textBox.Text.ShouldBe("5");
    }

    [TestCase("12", 12)]
    [TestCase("0", 0)]
    [TestCase("", 5)]
    [TestCase("abc", 5)]
    [TestCase("1.5", 5)]
    [TestCase("100", 5)]
    [TestCase("-1", 5)]
    public void ClearOnFocus_ShouldOnlyPassOnAValidValueWhenLeft_WhenTextIsTyped(string text, int expected)
    {
        foreach (bool behaviorIsFirst in new[] { true, false })
        {
            // Arrange
            int writes = 0;
            NumericMemoryValueViewModel stat = new("Stat", () => _ram, value =>
            {
                _ram = value;
                writes++;
            });
            _ram = 5;
            TextBox textBox = new() { DataContext = stat };
            ClearOnFocusBehavior.SetIsEnabled(textBox, behaviorIsFirst);
            Binding binding = new(nameof(NumericMemoryValueViewModel.Value)) { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus };
            binding.ValidationRules.Add(new NumericRangeValidationRule { Minimum = 0, Maximum = 99 });
            textBox.SetBinding(TextBox.TextProperty, binding);
            ClearOnFocusBehavior.SetIsEnabled(textBox, true);
            UiThread.ProcessQueue();

            // Act & Assert
            Focus(textBox);
            textBox.Text.ShouldBeEmpty();

            textBox.Text = text;
            writes.ShouldBe(0);

            Blur(textBox);
            _ram.ShouldBe(expected);
            writes.ShouldBe(text == expected.ToString() ? 1 : 0);
            textBox.Text.ShouldBe(expected.ToString());
            System.Windows.Controls.Validation.GetHasError(textBox).ShouldBeFalse();
        }
    }

    [Test]
    public void ClearOnFocus_ShouldKeepTheText_WhenTextBoxIsReadOnly()
    {
        // Arrange
        ClearOnFocusBehavior.SetIsEnabled(_textBox, true);
        _textBox.IsReadOnly = true;

        // Act
        Focus(_textBox);

        // Assert
        _textBox.Text.ShouldBe("5");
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
    public void ContextMenuDisabled_ShouldReplaceDefaultMenuAndUndoIt_WhenToggled()
    {
        // Act & Assert
        ContextMenuBehavior.SetIsDisabled(_textBox, true);
        _textBox.ContextMenu.ShouldNotBeNull().Items.Count.ShouldBe(0);

        ContextMenuBehavior.SetIsDisabled(_textBox, false);
        _textBox.ReadLocalValue(FrameworkElement.ContextMenuProperty).ShouldBe(DependencyProperty.UnsetValue);
    }

    [Test]
    public void LockAndEditing_ShouldReachTheValue_WhenItIsInAPropertyOfTheDataContext()
    {
        // Arrange: this is how the fields of the cheat sheet are bound.
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());
        _root.DataContext = new { Page = new { Stat = _stat } };
        _textBox.SetBinding(TextBox.TextProperty, new Binding("Page.Stat.Value"));
        UiThread.ProcessQueue();
        _textBox.Text.ShouldBe("5");

        // Act & Assert
        RightClick(_textBox);
        _stat.IsLocked.ShouldBeTrue();

        Focus(_textBox);
        _stat.IsEditing.ShouldBeTrue();
        Blur(_textBox);
        _stat.IsEditing.ShouldBeFalse();
    }

    [Test]
    public void LockAndEditing_ShouldDoNothing_WhenTheInputHasNoValueThatCanBeLocked()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());
        TextBox unbound = new();
        TextBox other = new() { DataContext = new { Text = new { Value = "text" } } };
        other.SetBinding(TextBox.TextProperty, new Binding("Text.Value") { Mode = BindingMode.OneWay });
        _root.Children.Add(unbound);
        _root.Children.Add(other);
        UiThread.ProcessQueue();

        foreach (TextBox textBox in new[] { unbound, other })
        {
            // Act
            RightClick(textBox);
            Focus(textBox);
            Blur(textBox);

            // Assert
            LockState.GetIsLocked(textBox).ShouldBeFalse();
        }
    }

    [Test]
    public void Behaviors_ShouldStop_WhenTheyAreRemoved()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());
        Interaction.GetBehaviors(_root).Add(new CommitOnBackgroundClickBehavior());
        ClearOnFocusBehavior.SetIsEnabled(_textBox, true);

        // Act
        Interaction.GetBehaviors(_root).Clear();
        ClearOnFocusBehavior.SetIsEnabled(_textBox, false);
        RightClick(_textBox);
        Focus(_textBox);

        // Assert
        _stat.IsLocked.ShouldBeFalse();
        _stat.IsEditing.ShouldBeFalse();
        _textBox.Text.ShouldBe("5");
    }

    [Test]
    public void LockOnRightClick_ShouldLockAComboBoxAndACheckBox()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        bool flag = false;
        MemoryValueViewModel recruit = new("Recruit", () => flag, value => flag = value);
        CheckBox checkBox = new() { DataContext = recruit };
        checkBox.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, new Binding(nameof(MemoryValueViewModel.Value)));
        ComboBox comboBox = new() { ItemsSource = new[] { 5, 6 } };
        comboBox.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedValueProperty, new Binding(nameof(NumericMemoryValueViewModel.Value)));
        _root.Children.Add(checkBox);
        _root.Children.Add(comboBox);
        UiThread.ProcessQueue();

        // Act
        RightClick(checkBox);
        RightClick(comboBox);

        // Assert
        recruit.IsLocked.ShouldBeTrue();
        _stat.IsLocked.ShouldBeTrue();
        LockState.GetIsLocked(comboBox).ShouldBeTrue();
    }

    [Test]
    public void Behaviors_ShouldAlsoWork_WhenTheInputHandlesTheEventItself()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new LockOnRightClickBehavior());
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());
        _textBox.AddHandler(UIElement.MouseRightButtonUpEvent, new MouseButtonEventHandler((_, e) => e.Handled = true));
        _textBox.GotFocus += (_, e) => e.Handled = true;
        _textBox.LostFocus += (_, e) => e.Handled = true;

        // Act & Assert
        RightClick(_textBox);
        _stat.IsLocked.ShouldBeTrue();

        Focus(_textBox);
        _stat.IsEditing.ShouldBeTrue();
        Blur(_textBox);
        _stat.IsEditing.ShouldBeFalse();
    }

    [Test]
    public void SuspendRefresh_ShouldKeepEditing_WhenItIsRemovedInBetween()
    {
        // Arrange
        Interaction.GetBehaviors(_root).Add(new SuspendRefreshWhileEditingBehavior());
        Focus(_textBox);

        // Act
        Interaction.GetBehaviors(_root).Clear();
        Blur(_textBox);

        // Assert
        _stat.IsEditing.ShouldBeTrue();
    }

    [Test]
    public void CommitOnBackgroundClick_ShouldTakeTheFocusFromATextBox_UnlessTheClickIsInIt()
    {
        // Arrange
        CommitOnBackgroundClickBehavior sut = new();
        Interaction.GetBehaviors(_root).Add(sut);
        Button button = new();
        _root.Children.Add(button);
        Window window = new() { Content = _root, Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        window.Show();
        _root.Focusable.ShouldBeTrue();
        KeyboardNavigation.GetIsTabStop(_root).ShouldBeFalse();

        // Act & Assert
        Keyboard.Focus(_textBox).ShouldBe(_textBox);
        MouseDown(_textBox);
        Keyboard.FocusedElement.ShouldBe(_textBox);
        MouseDown(_root);
        Keyboard.FocusedElement.ShouldBe(_root);

        // Only a text box loses the focus.
        Keyboard.Focus(button);
        MouseDown(_root);
        Keyboard.FocusedElement.ShouldBe(button);

        Interaction.GetBehaviors(_root).Clear();
        Keyboard.Focus(_textBox);
        MouseDown(_root);
        Keyboard.FocusedElement.ShouldBe(_textBox);
        window.Close();

        static void MouseDown(UIElement element) => element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
    }

    [Test]
    public void HighlightLabel_ShouldMakeTheLabelFlash_OnlyWhileTheMouseIsOverTheRow()
    {
        // Arrange
        MapLabelsViewModelComponent labels = new();
        labels.SetItems([("Meat", 100, 100), ("Portable Potty", 100, 200)], true);
        labels.Place([], 500, 500);
        HighlightLabelBehavior.SetKey(_root, "Meat");
        HighlightLabelBehavior.SetLabels(_root, labels);

        // Act & Assert
        Raise(Mouse.MouseEnterEvent);
        GetHighlighted().ShouldBe(["Meat"]);
        Raise(Mouse.MouseLeaveEvent);
        GetHighlighted().ShouldBeEmpty();

        // The row disappears under the mouse.
        Raise(Mouse.MouseEnterEvent);
        _root.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
        GetHighlighted().ShouldBeEmpty();

        HighlightLabelBehavior.SetLabels(_root, null);
        Raise(Mouse.MouseEnterEvent);
        GetHighlighted().ShouldBeEmpty();

        void Raise(RoutedEvent routedEvent) => _root.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = routedEvent });

        IEnumerable<string> GetHighlighted() => labels.Labels.Where(label => label.IsHighlighted).Select(label => label.Key);
    }

    [Test]
    public void CacheWhileMoving_ShouldOnlyUseAPicture_WhileTheElementMoves()
    {
        // Act & Assert
        CacheWhileMovingBehavior.SetIsMoving(_root, true);
        System.Windows.Media.BitmapCache cache = _root.CacheMode.ShouldBeOfType<System.Windows.Media.BitmapCache>();
        cache.SnapsToDevicePixels.ShouldBeTrue();
        cache.RenderAtScale.ShouldBe(System.Windows.Media.VisualTreeHelper.GetDpi(_root).DpiScaleX);

        CacheWhileMovingBehavior.SetIsMoving(_root, false);
        _root.CacheMode.ShouldBeNull();
    }

    private static void Focus(UIElement element) => element.RaiseEvent(new RoutedEventArgs(UIElement.GotFocusEvent, element));

    private static void Blur(UIElement element) => element.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent, element));

    private static void RightClick(UIElement element) => element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = Mouse.MouseUpEvent });
}