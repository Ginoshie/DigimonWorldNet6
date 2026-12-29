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
        nameof(Page), typeof(FrameworkElement), typeof(SlidingPage), new PropertyMetadata(null, (d, _) => ((SlidingPage)d).ShowPage()));

    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(int), typeof(SlidingPage));

    private readonly TranslateTransform _movement = new();
    private readonly TranslateTransform _oldMovement = new();
    private readonly ContentControl _page;
    private readonly Image _oldPage;
    private int _shownPosition;
    private bool _isSliding;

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

    /// <summary>A page starts to slide in. That is later than when it was chosen, when another one was still sliding.</summary>
    public event Action<FrameworkElement?>? PageShown;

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

    /// <summary>Zero when the pages do not slide.</summary>
    public static TimeSpan SlideDuration => TimeSpan.FromMilliseconds(UserConfigurationManager.GeneralConfig.SlideSpeed switch
    {
        _ when !SystemParameters.ClientAreaAnimation => 0,
        SlideSpeed.Slow => 800,
        SlideSpeed.Fast => 300,
        SlideSpeed.Instant => 0,
        _ => 500
    });

    private void ShowPage()
    {
        // The running slide finishes first, and then shows the last chosen page.
        if (_isSliding || _page.Content == Page)
        {
            return;
        }

        double distance = Position < _shownPosition ? -ActualWidth : ActualWidth;
        _shownPosition = Position;
        TimeSpan duration = SlideDuration;

        // A page without a size is not drawn yet, so there is nothing to slide out.
        if (_page.Content is not FrameworkElement { ActualWidth: > 0 } oldPage || duration == TimeSpan.Zero || !IsVisible)
        {
            _page.Content = Page;
            PageShown?.Invoke(Page);
            return;
        }

        // The old page can only be in one place, so a picture of it slides out.
        _isSliding = true;
        _oldPage.Source = TakePicture(oldPage);
        Move(_oldMovement, 0);
        Move(_movement, distance);
        _page.Content = Page;

        // The first time a page is shown takes a moment. The movement only starts after that, or its first part would be skipped.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            DoubleAnimation slideOut = new(-distance, duration) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } };
            slideOut.Completed += (_, _) =>
            {
                _isSliding = false;
                _oldPage.Source = null;
                ShowPage();
            };
            _oldMovement.BeginAnimation(TranslateTransform.XProperty, slideOut);
            _movement.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, duration) { EasingFunction = slideOut.EasingFunction });
        });

        // After the page, so what moves along with it starts in the same frame and not one earlier.
        PageShown?.Invoke(Page);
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