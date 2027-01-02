using System;
using System.Linq;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DigimonWorld.Frontend.Handheld.Pages;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>The menu. The user can swipe it, or use the arrows at its sides.</summary>
public sealed partial class TabBar : UserControl
{
    // Less than one pixel is rounding.
    private const double TOLERANCE = 1;

    private static readonly TimeSpan _slideDuration = TimeSpan.FromMilliseconds(300);
    private static readonly Easing _easing = new CubicEaseInOut();

    private TimeSpan? _slideStart;
    private double _slideFrom;
    private double _slideTo;
    private bool _isSliding;

    public TabBar()
    {
        InitializeComponent();
        Loaded += (_, _) => ShowSelectedTab();

        // A swipe takes over from an arrow.
        Viewer.AddHandler(PointerPressedEvent, (_, _) => _isSliding = false, RoutingStrategies.Tunnel);
        Viewer.AddHandler(PointerWheelChangedEvent, (_, _) => _isSliding = false, RoutingStrategies.Tunnel);
    }

    // The start page can be one that is not in view.
    private void ShowSelectedTab()
    {
        if (DataContext is MainViewModel viewModel && viewModel.Tabs.FirstOrDefault(tab => tab.IsSelected) is { } selected)
        {
            Items.ContainerFromItem(selected)?.BringIntoView();
        }

        UpdateArrows();
    }

    private void OnLeftClick(object? sender, RoutedEventArgs e) => Scroll(-Viewer.Viewport.Width);

    private void OnRightClick(object? sender, RoutedEventArgs e) => Scroll(Viewer.Viewport.Width);

    private void Scroll(double distance)
    {
        bool wasSliding = _isSliding;
        _slideStart = null;
        _slideFrom = Viewer.Offset.X;
        _slideTo = Math.Clamp(Viewer.Offset.X + distance, 0, Math.Max(0, Viewer.Extent.Width - Viewer.Viewport.Width));
        _isSliding = true;

        if (!wasSliding)
        {
            TopLevel.GetTopLevel(this)?.RequestAnimationFrame(Slide);
        }
    }

    private void Slide(TimeSpan now)
    {
        if (!_isSliding)
        {
            return;
        }

        _slideStart ??= now;
        double progress = Math.Min((now - _slideStart.Value) / _slideDuration, 1);
        Viewer.Offset = new Vector(_slideFrom + (_slideTo - _slideFrom) * _easing.Ease(progress), 0);
        _isSliding = progress < 1;

        if (_isSliding)
        {
            TopLevel.GetTopLevel(this)?.RequestAnimationFrame(Slide);
        }
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => UpdateArrows();

    private void UpdateArrows()
    {
        Left.IsEnabled = Viewer.Offset.X > TOLERANCE;
        Right.IsEnabled = Viewer.Offset.X + Viewer.Viewport.Width < Viewer.Extent.Width - TOLERANCE;
    }
}