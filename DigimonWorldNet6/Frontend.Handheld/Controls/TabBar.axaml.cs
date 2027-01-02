using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DigimonWorld.Frontend.Handheld.Pages;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>The menu. The user can swipe it, or use the arrows at its sides.</summary>
public sealed partial class TabBar : UserControl
{
    // Less than one pixel is rounding.
    private const double TOLERANCE = 1;

    public TabBar()
    {
        InitializeComponent();
        Loaded += (_, _) => ShowSelectedTab();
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

    private void Scroll(double distance) => Viewer.Offset = new Vector(Math.Clamp(Viewer.Offset.X + distance, 0, Math.Max(0, Viewer.Extent.Width - Viewer.Viewport.Width)), 0);

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e) => UpdateArrows();

    private void UpdateArrows()
    {
        Left.IsEnabled = Viewer.Offset.X > TOLERANCE;
        Right.IsEnabled = Viewer.Offset.X + Viewer.Viewport.Width < Viewer.Extent.Width - TOLERANCE;
    }
}