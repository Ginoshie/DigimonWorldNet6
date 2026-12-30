using System.Text;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DigimonWorld.Frontend.Handheld.Pages;
using Domain;
using MemoryAccess;
using MemoryAccess.Core;

namespace DigimonWorld.Frontend.Handheld;

public sealed partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        HandheldPlatform.Initialize();

        // The names of the Digimon in the game are Shift-JIS.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IActivityApplicationLifetime lifetime)
        {
            LiveMemoryReader.Instance.Source = new RetroArchSource();
            LiveMemoryReader.Instance.Start();
            _ = UserDigimon.Instance;

            MainViewModel? viewModel = null;
            // Android can make the window again, and then the user is still on the same page.
            lifetime.MainViewFactory = () => new MainView { DataContext = viewModel ??= new MainViewModel() };
        }

        base.OnFrameworkInitializationCompleted();
    }
}