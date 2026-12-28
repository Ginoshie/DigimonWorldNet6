using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Frontend.WPF.Controls;

/// <summary>Shows a page. Another page slides in while the old one slides out: from the right when its button is lower in the menu, otherwise from the left.</summary>
public sealed class SlidingPage : Grid
{
    public static readonly DependencyProperty PageProperty = DependencyProperty.Register(
        nameof(Page), typeof(FrameworkElement), typeof(SlidingPage), new PropertyMetadata(null, (d, e) => ((SlidingPage)d).Show((FrameworkElement?)e.OldValue, (FrameworkElement?)e.NewValue)));

    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(int), typeof(SlidingPage));

    private readonly TranslateTransform _movement = new();
    private readonly TranslateTransform _oldMovement = new();
    private readonly ContentControl _page;
    private readonly Image _oldPage;
    private int _shownPosition;

    public SlidingPage()
    {
        ClipToBounds = true;
        _page = new ContentControl { RenderTransform = _movement, Focusable = false };
        _oldPage = new Image
        {
            RenderTransform = _oldMovement, Stretch = Stretch.None, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false
        };

        // A canvas takes no space, so a larger old page does not keep the window large.
        Children.Add(_page);
        Children.Add(new Canvas { Children = { _oldPage } });
    }

    public FrameworkElement? Page
    {
        get => (FrameworkElement?)GetValue(PageProperty);
        set => SetValue(PageProperty, value);
    }

    /// <summary>The place of the button of the page in the menu. Set it before the page.</summary>
    public int Position
    {
        get => (int)GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    private static TimeSpan SlideDuration => TimeSpan.FromMilliseconds(UserConfigurationManager.GeneralConfig.SlideSpeed switch
    {
        SlideSpeed.Slow => 800,
        SlideSpeed.Fast => 300,
        SlideSpeed.Instant => 0,
        _ => 500
    });

    private void Show(FrameworkElement? oldPage, FrameworkElement? newPage)
    {
        double distance = Position < _shownPosition ? -ActualWidth : ActualWidth;
        _shownPosition = Position;
        TimeSpan duration = SlideDuration;

        // A page without a size is not drawn yet: another button was pressed right after its own.
        if (oldPage is null || oldPage.ActualWidth == 0 || duration == TimeSpan.Zero || !IsVisible || !SystemParameters.ClientAreaAnimation)
        {
            _page.Content = newPage;
            return;
        }

        // The old page can only be in one place, so a picture of it slides out.
        ImageSource picture = TakePicture(oldPage);
        _oldPage.Source = picture;
        Move(_oldMovement, 0);
        Move(_movement, distance);
        _page.Content = newPage;

        // The first time a page is shown takes a moment. The movement only starts after that, or its first part would be skipped.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            // Another button was pressed in the meantime.
            if (_oldPage.Source != picture)
            {
                return;
            }

            DoubleAnimation slideOut = new(-distance, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } };
            slideOut.Completed += (_, _) =>
            {
                if (_oldPage.Source == picture)
                {
                    _oldPage.Source = null;
                }
            };
            _oldMovement.BeginAnimation(TranslateTransform.XProperty, slideOut);
            _movement.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, duration) { EasingFunction = slideOut.EasingFunction });
        });
    }

    private static void Move(TranslateTransform transform, double x)
    {
        transform.BeginAnimation(TranslateTransform.XProperty, null);
        transform.X = x;
    }

    private static RenderTargetBitmap TakePicture(FrameworkElement page)
    {
        DpiScale dpi = VisualTreeHelper.GetDpi(page);
        RenderTargetBitmap picture = new(
            (int)Math.Ceiling(page.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(page.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        picture.Render(page);
        picture.Freeze();

        return picture;
    }
}