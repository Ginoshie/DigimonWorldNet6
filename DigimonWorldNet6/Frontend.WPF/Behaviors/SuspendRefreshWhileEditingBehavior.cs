using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using Microsoft.Xaml.Behaviors;

namespace DigimonWorld.Frontend.WPF.Behaviors;

public sealed class SuspendRefreshWhileEditingBehavior : Behavior<FrameworkElement>
{
    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.AddHandler(UIElement.GotFocusEvent, new RoutedEventHandler(OnGotFocus), true);
        AssociatedObject.AddHandler(UIElement.LostFocusEvent, new RoutedEventHandler(OnLostFocus), true);
    }

    protected override void OnDetaching()
    {
        AssociatedObject.RemoveHandler(UIElement.GotFocusEvent, new RoutedEventHandler(OnGotFocus));
        AssociatedObject.RemoveHandler(UIElement.LostFocusEvent, new RoutedEventHandler(OnLostFocus));
        base.OnDetaching();
    }

    private void OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is TextBox textBox && ResolveEditable(textBox) is { } editable)
        {
            editable.IsEditing = true;
        }
    }

    private void OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is TextBox textBox && ResolveEditable(textBox) is { } editable)
        {
            editable.IsEditing = false;
        }
    }

    // Also for a binding with a longer path, like "Stat.Value", the source is the object that has the value.
    private static IEditableValue? ResolveEditable(TextBox textBox) => textBox.GetBindingExpression(TextBox.TextProperty)?.ResolvedSource as IEditableValue;
}