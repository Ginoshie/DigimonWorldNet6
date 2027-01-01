using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DigimonWorld.Frontend.Handheld.Updates;

public sealed partial class UpdateView : UserControl
{
    public UpdateView() => InitializeComponent();

    private async void OpenWebsite(object? sender, RoutedEventArgs e) => await TopLevel.GetTopLevel(this)!.Launcher.LaunchUriAsync(new Uri(AppUpdater.RELEASES_ADDRESS));
}