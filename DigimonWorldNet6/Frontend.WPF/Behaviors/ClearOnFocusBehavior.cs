using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DigimonWorld.Frontend.WPF.Behaviors;

/// <summary>
/// Empties an input when the user enters it. When the user leaves it empty or with an invalid value, the original value comes back.
/// Passing on a valid value is up to the binding: UpdateSourceTrigger=LostFocus, with a rule that checks the RawProposedValue.
/// </summary>
public static class ClearOnFocusBehavior
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(ClearOnFocusBehavior), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject element)
        => (bool)element.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(DependencyObject element, bool value)
        => element.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            textBox.GotFocus += OnGotFocus;
            textBox.LostFocus += OnLostFocus;
        }
        else
        {
            textBox.GotFocus -= OnGotFocus;
            textBox.LostFocus -= OnLostFocus;
        }
    }

    private static void OnGotFocus(object sender, RoutedEventArgs e)
    {
        TextBox textBox = (TextBox)sender;

        if (!textBox.IsReadOnly)
        {
            textBox.SetCurrentValue(TextBox.TextProperty, string.Empty);
        }
    }

    private static void OnLostFocus(object sender, RoutedEventArgs e)
    {
        // The binding can have handled this event before or after this method: the outcome is the same.
        if (((TextBox)sender).GetBindingExpression(TextBox.TextProperty) is { } expression && !expression.ValidateWithoutUpdate())
        {
            System.Windows.Controls.Validation.ClearInvalid(expression);
            expression.UpdateTarget();
        }
    }
}