using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Slides its child out from under what is above it, and back. What is below it moves along.</summary>
public sealed class SlidingContent : Decorator
{
    public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty.Register<SlidingContent, bool>(nameof(IsOpen));

    public static readonly StyledProperty<double> ProgressProperty = AvaloniaProperty.Register<SlidingContent, double>(nameof(Progress));

    private static readonly TimeSpan _duration = TimeSpan.FromMilliseconds(300);

    static SlidingContent() => AffectsMeasure<SlidingContent>(ProgressProperty);

    public SlidingContent()
    {
        ClipToBounds = true;
        IsVisible = false;
        Transitions = [new DoubleTransition { Property = ProgressProperty, Duration = _duration, Easing = new CubicEaseInOut() }];
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>From 0 (closed) to 1 (open).</summary>
    public double Progress
    {
        get => GetValue(ProgressProperty);
        private set => SetValue(ProgressProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsOpenProperty)
        {
            Progress = IsOpen ? 1 : 0;
        } else if (change.Property == ProgressProperty)
        {
            IsVisible = Progress > 0;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize.WithHeight(double.PositiveInfinity));

        return size.WithHeight(size.Height * Progress);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double height = Child?.DesiredSize.Height ?? 0;
        Child?.Arrange(new Rect(0, finalSize.Height - height, finalSize.Width, height));

        return finalSize;
    }
}