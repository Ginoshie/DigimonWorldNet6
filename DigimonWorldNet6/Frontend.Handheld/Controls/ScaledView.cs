using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Makes its child as large as the screen allows, so the app looks the same on every screen, whatever scale Android uses. A screen with another shape gives the child more room.</summary>
public sealed class ScaledView : Decorator
{
    private const double WIDTH = 560;
    private const double HEIGHT = 488;

    protected override Size MeasureOverride(Size availableSize)
    {
        double scale = GetScale(availableSize);

        // Android gives the window no size at first.
        if (scale > 0)
        {
            Child?.Measure(availableSize / scale);
        }

        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double scale = GetScale(finalSize);

        if (Child != null && scale > 0)
        {
            Child.RenderTransformOrigin = RelativePoint.TopLeft;
            Child.RenderTransform = new ScaleTransform(scale, scale);
            Child.Arrange(new Rect(finalSize / scale));
        }

        return finalSize;
    }

    private static double GetScale(Size size) => Math.Min(size.Width / WIDTH, size.Height / HEIGHT);
}