using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DigimonWorld.Frontend.Common.Constants;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed partial class AboutView : UserControl
{
    public AboutView() => InitializeComponent();

    private async void OpenYouTube(object? sender, RoutedEventArgs e) => await TopLevel.GetTopLevel(this)!.Launcher.LaunchUriAsync(new Uri($"https://{Url.YOUTUBE_ADDRESS}"));
}