using System;
using Avalonia.Controls;
using Avalonia.Threading;

namespace DigimonWorld.Frontend.Handheld.Setup;

public sealed partial class SetupView : UserControl
{
    private static readonly TimeSpan _refreshInterval = TimeSpan.FromSeconds(1);

    public SetupView()
    {
        InitializeComponent();

        // On a device with two screens, Android does not tell when the user comes back from the settings.
        DispatcherTimer timer = new() { Interval = _refreshInterval };
        timer.Tick += (_, _) =>
        {
            if (DataContext is SetupViewModel { IsShown: true } viewModel)
            {
                viewModel.Refresh();
            }
        };
        AttachedToVisualTree += (_, _) => timer.Start();
        DetachedFromVisualTree += (_, _) => timer.Stop();
    }
}