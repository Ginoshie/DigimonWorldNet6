using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using Microsoft.Xaml.Behaviors;

namespace DigimonWorld.Frontend.WPF.Behaviors;

public sealed class LockOnRightClickBehavior : Behavior<FrameworkElement>
{
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.AddHandler(UIElement.MouseRightButtonUpEvent, new MouseButtonEventHandler(OnRightButtonUp), true);
    }

    protected override void OnDetaching()
    {
        AssociatedObject.RemoveHandler(UIElement.MouseRightButtonUpEvent, new MouseButtonEventHandler(OnRightButtonUp));
        base.OnDetaching();
    }

    private void OnRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (FindInputControl(e.OriginalSource) is not { IsEnabled: true } control || ResolveLockable(control) is not { } lockable)
        {
            return;
        }

        lockable.IsLocked = !lockable.IsLocked;
        LockState.SetIsLocked(control, lockable.IsLocked);
    }

    private static FrameworkElement? FindInputControl(object? source)
    {
        DependencyObject? current = source as DependencyObject;
        while (current is not null)
        {
            if (current is TextBox or ToggleButton or ComboBox)
            {
                return (FrameworkElement)current;
            }

            current = current is Visual or Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    private static ILockableValue? ResolveLockable(FrameworkElement control)
    {
        DependencyProperty? property = control switch
        {
            TextBox => TextBox.TextProperty,
            ToggleButton => ToggleButton.IsCheckedProperty,
            ComboBox => Selector.SelectedValueProperty,
            _ => null
        };

        // Also for a binding with a longer path, like "Stat.Value", this is the object that has the value.
        return property is null ? null : control.GetBindingExpression(property)?.ResolvedSource as ILockableValue;
    }
}
