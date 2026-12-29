using System.Windows;
using System.Windows.Media;

namespace DigimonWorld.Frontend.WPF.Behaviors;

/// <summary>Moves a picture of an element while it slides, because drawing all of its content again for every frame is slow. When it stands still, it is drawn normally.</summary>
public static class CacheWhileMovingBehavior
{
    public static readonly DependencyProperty IsMovingProperty = DependencyProperty.RegisterAttached(
        "IsMoving", typeof(bool), typeof(CacheWhileMovingBehavior), new PropertyMetadata(false, OnIsMovingChanged));

    public static bool GetIsMoving(DependencyObject element) => (bool)element.GetValue(IsMovingProperty);

    public static void SetIsMoving(DependencyObject element, bool value) => element.SetValue(IsMovingProperty, value);

    private static void OnIsMovingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        UIElement element = (UIElement)d;

        // As sharp as the monitor, so the user does not see the change.
        element.CacheMode = (bool)e.NewValue ? new BitmapCache(VisualTreeHelper.GetDpi(element).DpiScaleX) { SnapsToDevicePixels = true } : null;
    }
}