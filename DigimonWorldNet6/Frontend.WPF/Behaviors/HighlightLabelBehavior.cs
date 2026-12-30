using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

namespace DigimonWorld.Frontend.WPF.Behaviors;

/// <summary>Makes the labels on the map flash that belong to the row under the mouse.</summary>
public static class HighlightLabelBehavior
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
        "Key", typeof(string), typeof(HighlightLabelBehavior), new PropertyMetadata(null));

    public static readonly DependencyProperty LabelsProperty = DependencyProperty.RegisterAttached(
        "Labels", typeof(MapLabelsViewModelComponent), typeof(HighlightLabelBehavior), new PropertyMetadata(null, OnLabelsChanged));

    public static string? GetKey(DependencyObject element) => (string?)element.GetValue(KeyProperty);

    public static void SetKey(DependencyObject element, string? value) => element.SetValue(KeyProperty, value);

    public static MapLabelsViewModelComponent? GetLabels(DependencyObject element) => (MapLabelsViewModelComponent?)element.GetValue(LabelsProperty);

    public static void SetLabels(DependencyObject element, MapLabelsViewModelComponent? value) => element.SetValue(LabelsProperty, value);

    private static void OnLabelsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        FrameworkElement row = (FrameworkElement)d;
        row.MouseEnter -= OnMouseEnter;
        row.MouseLeave -= OnMouseLeave;
        row.Unloaded -= OnMouseLeave;

        if (e.NewValue != null)
        {
            row.MouseEnter += OnMouseEnter;
            row.MouseLeave += OnMouseLeave;
            // The row under the mouse can disappear when the lists change.
            row.Unloaded += OnMouseLeave;
        }
    }

    private static void OnMouseEnter(object sender, RoutedEventArgs e) => GetLabels((DependencyObject)sender)?.Highlight(GetKey((DependencyObject)sender));

    private static void OnMouseLeave(object sender, RoutedEventArgs e) => GetLabels((DependencyObject)sender)?.Highlight(null);
}