using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed partial class DigiRadarView : UserControl
{
    public DigiRadarView() => InitializeComponent();

    private void OnSyncClick(object? sender, RoutedEventArgs e)
    {
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)DataContext!;
        page.SyncScreen = !page.SyncScreen;
    }
}