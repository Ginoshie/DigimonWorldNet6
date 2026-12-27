using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace DigimonWorld.Frontend.WPF.Behaviors;

/// <summary>Moves an element on a <see cref="Canvas"/> to its new place in small steps, instead of all at once.</summary>
public static class GlideBehavior
{
    private const double MAXIMUM_DISTANCE = 60;

    // A bit longer than a step of the game (50 ms), so the element does not stop in between. Longer than this only makes it run behind.
    private static readonly Duration _duration = TimeSpan.FromMilliseconds(60);

    public static readonly DependencyProperty LeftProperty = DependencyProperty.RegisterAttached(
        "Left", typeof(double), typeof(GlideBehavior), new PropertyMetadata(double.NaN, (element, e) => Move(element, Canvas.LeftProperty, (double)e.NewValue)));

    public static readonly DependencyProperty TopProperty = DependencyProperty.RegisterAttached(
        "Top", typeof(double), typeof(GlideBehavior), new PropertyMetadata(double.NaN, (element, e) => Move(element, Canvas.TopProperty, (double)e.NewValue)));

    public static double GetLeft(DependencyObject element) => (double)element.GetValue(LeftProperty);

    public static void SetLeft(DependencyObject element, double value) => element.SetValue(LeftProperty, value);

    public static double GetTop(DependencyObject element) => (double)element.GetValue(TopProperty);

    public static void SetTop(DependencyObject element, double value) => element.SetValue(TopProperty, value);

    private static void Move(DependencyObject d, DependencyProperty property, double value)
    {
        UIElement element = (UIElement)d;

        // A new marker, or one that is on another screen now, has nothing to glide from.
        if (!(Math.Abs((double)element.GetValue(property) - value) <= MAXIMUM_DISTANCE))
        {
            element.BeginAnimation(property, null);
            element.SetValue(property, value);
            return;
        }

        element.BeginAnimation(property, new DoubleAnimation(value, _duration));
    }
}