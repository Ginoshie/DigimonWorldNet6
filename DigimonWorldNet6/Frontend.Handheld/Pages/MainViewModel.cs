using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.HistoricEvolutionPicker;
using DigimonWorld.Frontend.Common.TamerVision;
using DigimonWorld.Frontend.Common.Training;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Inputs;
using DigimonWorld.Frontend.Handheld.Setup;
using DigimonWorld.Frontend.Handheld.Updates;
using MemoryAccess.Core;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>The page that is open, with the menu and what can lie over the page.</summary>
public sealed class MainViewModel : BaseViewModel, IDisposable
{
    private readonly CompositeDisposable _disposables;

    public MainViewModel()
    {
        Tabs =
        [
            new PageTab("Tamer Vision", "Images/Icons/Items/Misc/AS Decoder.png", () => new TamerVisionViewModel(), Select),
            new PageTab("Calculator", "Images/Icons/Menu/gauge-menu1.png", () => new CalculatorPageViewModel(), Select),
            new PageTab("Evo Tree", "Images/Icons/Menu/evo-tree-helper-menu.png", () => new EvoTreePageViewModel(), Select),
            new PageTab("Digi-Radar", "Images/Icons/Menu/digi-radar-menu.png", () => new DigiRadarPageViewModel(), Select),
            new PageTab("Cheat Sheet", "Images/Icons/Menu/cheat-engine-menu.png", () => new CheatSheetPageViewModel(), Select),
            new PageTab(TrainingText.TITLE, "Images/Icons/Menu/training-menu.png", () => new TrainingViewModel(), Select),
            new PageTab("Settings", "Images/Icons/Menu/settings-menu.png", () => new SettingsViewModel(), Select)
        ];

        Setup = RetroArchDevice.Current is { } device ? new SetupViewModel(device, new RetroArchCommands(), () => HelpIsShown = true) : null;
        ConnectCommand = new CommandHandler(Connect);
        CloseConnectionCommand = new CommandHandler(() => ConnectionIsClosed = true);
        HideHelpCommand = new CommandHandler(() => HelpIsShown = false);
        ShowAboutCommand = new CommandHandler(() => AboutIsShown = true);
        HideAboutCommand = new CommandHandler(() => AboutIsShown = false);
        ShowHistoricEvolutionsCommand = new CommandHandler(() => HistoricEvolutionsAreShown = true);
        HideHistoricEvolutionsCommand = new CommandHandler(() => HistoricEvolutionsAreShown = false);

        _disposables = new CompositeDisposable(
            HistoricEvolutions,
            EmulatorLinkEventHub.EmulatorConnectedObservable.ObserveOn(SynchronizationContext.Current!).Subscribe(isConnected => IsConnected = isConnected),
            EmulatorLinkEventHub.EmulatorWaitsForSaveObservable.DistinctUntilChanged().ObserveOn(SynchronizationContext.Current!).Subscribe(OnWaitsForSaveChanged),
            EmulatorLinkEventHub.EmulatorInvalidRomDetectedObservable.ObserveOn(SynchronizationContext.Current!).Subscribe(_ => ConnectionText = "This game is not the US version of Digimon World. Open another ROM in RetroArch.")
        );

        Select(Tabs[FindStartPage()]);
    }

    public IReadOnlyList<PageTab> Tabs { get; }

    public object? Page
    {
        get;
        private set => SetField(ref field, value);
    }

    public NumberPadViewModel NumberPad { get; } = new();

    public HistoricEvolutionPickerViewModel HistoricEvolutions { get; } = new();

    /// <summary>Null when the app cannot set up RetroArch, so there are only the steps to do it by hand.</summary>
    public SetupViewModel? Setup { get; }

    public UpdateViewModel Update { get; } = new(AppUpdater.Current);

    public ICommand ConnectCommand { get; }

    /// <summary>Closes the bar at the top until it has something else to tell, or the connection is lost again.</summary>
    public ICommand CloseConnectionCommand { get; }

    public ICommand HideHelpCommand { get; }

    public ICommand ShowAboutCommand { get; }

    public ICommand HideAboutCommand { get; }

    public ICommand ShowHistoricEvolutionsCommand { get; }

    public ICommand HideHistoricEvolutionsCommand { get; }

    public bool HelpIsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool AboutIsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool HistoricEvolutionsAreShown
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool IsConnected
    {
        get;
        private set
        {
            SetField(ref field, value);
            ConnectionIsClosed = false;
        }
    }

    /// <summary>Whether the bar at the top tells why there is no connection.</summary>
    public bool ConnectionIsShown => !IsConnected && !ConnectionIsClosed;

    private bool ConnectionIsClosed
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(nameof(ConnectionIsShown));
        }
    }

    /// <summary>Whether the game is found, but no save is loaded yet.</summary>
    public bool WaitsForSave
    {
        get;
        private set => SetField(ref field, value);
    }

    public string ConnectionText
    {
        get;
        private set
        {
            if (SetField(ref field, value))
            {
                ConnectionIsClosed = false;
            }
        }
    } = string.Empty;

    private void OnWaitsForSaveChanged(bool waitsForSave)
    {
        WaitsForSave = waitsForSave;
        ConnectionText = waitsForSave ? "Game found. Load your save, or start a new game, to connect." : "Not connected. Start the game, or tap here for the setup.";
    }

    private void Connect()
    {
        if (Setup == null)
        {
            HelpIsShown = true;
        } else
        {
            Setup.Show();
        }
    }

    // The order of the menu. The wiki is not in this app.
    private static int FindStartPage() => UserConfigurationManager.GeneralConfig.StartPage switch
    {
        StartPage.TamerVision => 0,
        StartPage.EvoTree => 2,
        StartPage.DigiRadar => 3,
        StartPage.CheatSheet => 4,
        StartPage.Training => 5,
        _ => 1
    };

    private void Select(PageTab selected)
    {
        if (selected.IsSelected)
        {
            return;
        }

        bool isNew = !selected.IsOpened;

        foreach (PageTab tab in Tabs)
        {
            tab.IsSelected = tab == selected;
        }

        Page = selected.Page;

        if (!isNew && Page is INarratedPage page)
        {
            page.SpeakAgain();
        }

        if (Tabs.FirstOrDefault(tab => tab.IsOpened && tab.Page is DigiRadarPageViewModel)?.Page is DigiRadarPageViewModel radar)
        {
            radar.IsShown = radar == Page;
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();

        foreach (IDisposable page in Tabs.Where(tab => tab.IsOpened).Select(tab => tab.Page).OfType<IDisposable>())
        {
            page.Dispose();
        }
    }
}