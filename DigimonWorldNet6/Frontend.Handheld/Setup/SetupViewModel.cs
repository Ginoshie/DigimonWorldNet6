using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Pages;
using MemoryAccess.Core;
using MemoryAccess.Disc;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Frontend.Handheld.Setup;

/// <summary>Installs what is missing to connect to the game. The user can start the game from here or in RetroArch itself, always with their own settings of RetroArch.</summary>
public sealed class SetupViewModel : BaseViewModel
{
    private const string BETA_TEXT = "The app downloads a beta version (\"nightly build\") from the official website of RetroArch, about 230 MB. The normal version can't connect to this app yet. A beta version can have more bugs.";
    private const string INSTALL_TEXT = $"The game runs in RetroArch, a free emulator.\n\n{BETA_TEXT}";
    private const string UPDATE_TEXT = $"Your version of RetroArch is too old to connect to.\n\n{BETA_TEXT}\n\nYour saves, buttons and other settings stay the same.";
    private const string OTHER_STORE_TEXT = "Your RetroArch comes from another store and can't be updated from here.\n\nMake a copy of your saves and settings, remove RetroArch from your device and come back here to install the right version.";
    private const string NETWORK_TEXT = "RetroArch only talks to other apps when you allow it:\n\n1. In RetroArch, open Settings, then Network.\n2. Scroll almost to the bottom and turn on Network Commands.\n3. Go back to the main menu, choose Quit and open RetroArch again.\n\nOther devices on your network can then control RetroArch too, so only play on a network you trust. Your other settings stay the same.";
    private const string CORE_TEXT = "The core is the part of RetroArch that plays PlayStation games. PCSX ReARMed runs well on every device. Beetle PSX is more accurate, but needs a faster one.\n\nEach core has its own saves. To keep yours, copy it to the folder of the other core in RetroArch/saves.";
    private const string NO_ANSWER = "RetroArch doesn't respond. Open it, tap its screen once and try again.";
    private const string NO_CONNECTION = "RetroArch was started, but it doesn't respond. Tap its screen once. If this message stays, check the step above.";
    private const string GAME_IS_OPEN = "Save your game and close it in RetroArch first, then try again.";
    private const string NO_GAME = "RetroArch could not open your ROM. Try again, or choose another ROM.";

    // The version of January 2027 cannot open any other file on Android, and RetroArch does not answer after it.
    private const string NO_GAME_IN_BEETLE_PSX = "Beetle PSX could not open your ROM. Close RetroArch completely before you try again.";

    // Of a disc that is compressed the Digi-Radar cannot read the screens, but RetroArch can play it.
    private const string COMPRESSED_EXTENSION = ".chd";

    private readonly RetroArchDevice _device;
    private readonly RetroArchCommands _commands;
    private readonly SetupStep _install;
    private readonly SetupStep _access;
    private readonly SetupStep _network;
    private readonly SetupStep _core;

    // Only RetroArch itself knows these, and it is not always open. So the app remembers what it said the last time.
    private bool _isAnswering = Config.RetroArchIsSetUp || Config.BeetlePsxIsSetUp;
    private bool _isAsking;
    private SetupStep? _current;

    /// <param name="showHelp">Opens the steps to do everything by hand.</param>
    public SetupViewModel(RetroArchDevice device, RetroArchCommands commands, Action showHelp)
    {
        _device = device;
        _commands = commands;

        _install = new SetupStep("Install RetroArch", INSTALL_TEXT, "Install beta version", Install);
        _access = new SetupStep("Allow file access", "RetroArch needs access to your files to open your ROM. Turn on the switch on the next screen and come back here.", "Open settings", device.OpenFileAccess);
        _network = new SetupStep("Turn on Network Commands", NETWORK_TEXT, "Open RetroArch", device.Open);
        _core = new SetupStep("Install the PlayStation core", CORE_TEXT, "Install", InstallCore) { HasCoreChoice = true };
        Steps = [_install, _access, _network, _core];

        ToggleCommand = new RelayCommand<SetupStep>(step => Open(step.IsOpen ? null : step));
        UsePcsxRearmedCommand = new CommandHandler(() => Use(RetroArchCore.PcsxRearmed));
        UseBeetlePsxCommand = new CommandHandler(() => Use(RetroArchCore.BeetlePsx));
        ChooseGameCommand = new CommandHandler(ChooseGame);
        StartCommand = new CommandHandler(Start);
        HideCommand = new CommandHandler(() => IsShown = false);
        ShowHelpCommand = new CommandHandler(showHelp);

        ShowSteps();
        IsShown = !IsReady;
    }

    public IReadOnlyList<SetupStep> Steps { get; }

    /// <summary>Opens a step, or closes it when it is open.</summary>
    public ICommand ToggleCommand { get; }

    public ICommand UsePcsxRearmedCommand { get; }

    public ICommand UseBeetlePsxCommand { get; }

    public bool UsesPcsxRearmed => Config.Core == RetroArchCore.PcsxRearmed;

    public bool UsesBeetlePsx => Config.Core == RetroArchCore.BeetlePsx;

    public string ReadyText => $"Everything is installed. Start Digimon World here, or in RetroArch with the core {RetroArchCommands.GetName(Config.Core)}. Load your save and the connection is made within a few seconds.\n\nNo connection? Check in RetroArch that Network Commands is still on: open Settings, then Network.";

    /// <summary>Whether the chosen core cannot open the chosen ROM.</summary>
    public bool NeedsOtherGame => UsesBeetlePsx && FindGamePath() is { } path && !IsCompressed(path);

    public ICommand ChooseGameCommand { get; }

    public ICommand StartCommand { get; }

    public ICommand HideCommand { get; }

    public ICommand ShowHelpCommand { get; }

    public bool IsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool IsBusy
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(IsIdle));
        }
    }

    public bool IsIdle => !IsBusy;

    public bool IsReady => Steps.All(step => step.IsDone);

    public bool HasGame => FindGamePath() != null;

    public string GameName => FindGamePath() is { } path ? Path.GetFileName(path) : "No ROM chosen";

    /// <summary>What the app is doing, or what went wrong.</summary>
    public string Status
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public bool HasProblem
    {
        get;
        private set => SetField(ref field, value);
    }

    private static EmulatorLinkConfig Config => UserConfigurationManager.EmulatorLinkConfig;

    private static bool HasCore => Config.Core == RetroArchCore.BeetlePsx ? Config.BeetlePsxIsSetUp : Config.RetroArchIsSetUp;

    public void Show()
    {
        ShowSteps();
        Open(_current);
        IsShown = true;
    }

    /// <summary>The user can do something outside the app, like in the settings of Android or RetroArch.</summary>
    public async void Refresh()
    {
        if (IsBusy || _isAsking)
        {
            return;
        }

        ShowSteps();

        if (!_install.IsDone)
        {
            return;
        }

        bool wasReady = IsReady;
        _isAsking = true;
        await AskRetroArch();
        _isAsking = false;

        if (!IsBusy)
        {
            ShowSteps();

            if (IsReady && !wasReady)
            {
                HasProblem = false;
                Status = string.Empty;
            }
        }
    }

    private void ShowSteps()
    {
        RetroArchState state = _device.State;

        if (state == RetroArchState.Missing)
        {
            Remember(false, []);
        }

        _install.IsDone = state == RetroArchState.Ready;
        _install.Text = state switch
        {
            RetroArchState.Outdated => UPDATE_TEXT,
            RetroArchState.FromOtherStore => OTHER_STORE_TEXT,
            _ => INSTALL_TEXT
        };
        _install.ButtonText = state switch
        {
            RetroArchState.Outdated => "Update to beta version",
            RetroArchState.FromOtherStore => "Check again",
            _ => "Install beta version"
        };
        _access.IsDone = _install.IsDone && _device.HasFileAccess;
        _network.IsDone = _install.IsDone && _isAnswering;
        _core.IsDone = _install.IsDone && HasCore;

        SetupStep? current = Steps.FirstOrDefault(step => !step.IsDone);

        // The user can have opened another step, so that one only closes when there is something new to do.
        if (current != _current)
        {
            _current = current;
            Open(current);
        }

        foreach (SetupStep step in Steps)
        {
            step.IsCurrent = step == current;
        }

        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(HasGame));
        OnPropertyChanged(nameof(GameName));
        OnPropertyChanged(nameof(NeedsOtherGame));
    }

    private void Use(RetroArchCore core)
    {
        Config.Core = core;
        UserConfigurationManager.SaveConfiguration();
        HasProblem = false;
        Status = string.Empty;
        ShowSteps();
        Open(_core);
        OnPropertyChanged(nameof(UsesPcsxRearmed));
        OnPropertyChanged(nameof(UsesBeetlePsx));
        OnPropertyChanged(nameof(ReadyText));
        Refresh();
    }

    private void Open(SetupStep? open)
    {
        foreach (SetupStep step in Steps)
        {
            step.IsOpen = step == open;
        }
    }

    /// <summary>No answer says nothing: RetroArch can be closed.</summary>
    private async Task AskRetroArch()
    {
        IReadOnlyList<RetroArchCore>? cores = await Task.Run(() => _commands.IsPlaying() == null ? null : _commands.FindCores());

        if (cores != null)
        {
            Remember(true, cores);
        }
    }

    private void Remember(bool isAnswering, IReadOnlyList<RetroArchCore> cores)
    {
        _isAnswering = isAnswering;
        (bool, bool) isSetUp = (cores.Contains(RetroArchCore.PcsxRearmed), cores.Contains(RetroArchCore.BeetlePsx));

        if ((Config.RetroArchIsSetUp, Config.BeetlePsxIsSetUp) != isSetUp)
        {
            (Config.RetroArchIsSetUp, Config.BeetlePsxIsSetUp) = isSetUp;
            UserConfigurationManager.SaveConfiguration();
        }
    }

    private async void Install()
    {
        if (_device.State == RetroArchState.FromOtherStore)
        {
            ShowSteps();

            return;
        }

        await Do("Downloading RetroArch...", async () =>
        {
            await _device.Install(new Progress<int>(percentage =>
            {
                if (IsBusy)
                {
                    Status = percentage < 100 ? $"Downloading RetroArch: {percentage}%" : "Installing RetroArch...";
                }
            }));

            return null;
        });
    }

    private async void InstallCore() => await Do("Installing the PlayStation core. This takes a moment, please don't touch RetroArch.", async () =>
    {
        bool? isPlaying = await Task.Run(_commands.IsPlaying);

        if (isPlaying != false)
        {
            return isPlaying == null ? NO_ANSWER : GAME_IS_OPEN;
        }

        RetroArchCore core = Config.Core;

        if (!await Task.Run(() => _commands.InstallCore(core)))
        {
            return $"The PlayStation core could not be installed. Check your internet connection and try again.\n\nYou can also do it in RetroArch: open Load Core, then Download a Core, and choose Sony - PlayStation ({RetroArchCommands.GetName(core)}).";
        }

        Remember(true, await Task.Run(_commands.FindCores));

        return null;
    });

    private string? FindGamePath() => (UserConfigurationManager.EmulatorLinkConfig.GamePath ?? UserConfigurationManager.DigiRadarConfig.DiscPath) is { } address ? _device.FindPath(address) : null;

    private async void ChooseGame()
    {
        if (IsBusy || await DigiRadarPageViewModel.ChooseFile() is not { } address)
        {
            return;
        }

        await Do("Reading your ROM...", async () =>
        {
            if (_device.FindPath(address) is not { } path)
            {
                return "RetroArch can't open a file from this place. Put your ROM in a folder on your device or SD card.";
            }

            if (!IsCompressed(path) && await Task.Run(() => FindProblem(address)) is { } problem)
            {
                return problem;
            }

            UserConfigurationManager.EmulatorLinkConfig.GamePath = address;
            UserConfigurationManager.SaveConfiguration();

            return null;
        });
    }

    private static bool IsCompressed(string path) => Path.GetExtension(path).Equals(COMPRESSED_EXTENSION, StringComparison.OrdinalIgnoreCase);

    private static string? FindProblem(string address)
    {
        try
        {
            _ = new GameDisc(address);

            return null;
        }
        catch (InvalidDataException exception)
        {
            return $"{exception.Message.TrimEnd('.')}, choose the BIN, ISO or CHD file of the US version.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return "This file can't be opened, choose another ROM.";
        }
    }

    private async void Start()
    {
        if (!IsReady || FindGamePath() is not { } gamePath)
        {
            return;
        }

        await Do("Starting the game...", async () =>
        {
            // Starting another one would close the game that is open, without saving.
            if (await Task.Run(_commands.IsPlaying) == true)
            {
                _device.Open();
            } else
            {
                _device.Start(gamePath, Config.Core);

                if (await Task.Run(WaitForGame) is not true and var isPlaying)
                {
                    if (NeedsOtherGame)
                    {
                        return NO_GAME_IN_BEETLE_PSX;
                    }

                    if (isPlaying == null)
                    {
                        // The user can have reset RetroArch since the setup, which turns Network Commands off.
                        Remember(false, []);

                        return NO_CONNECTION;
                    }

                    return NO_GAME;
                }
            }

            IsShown = false;

            return null;
        });
    }

    /// <returns>Null when RetroArch does not answer.</returns>
    private bool? WaitForGame()
    {
        const int MAXIMUM_SECONDS = 15;
        Stopwatch waited = Stopwatch.StartNew();
        bool? isPlaying = null;

        while (isPlaying != true && waited.Elapsed.TotalSeconds < MAXIMUM_SECONDS)
        {
            Thread.Sleep(500);
            isPlaying = _commands.IsPlaying();
        }

        return isPlaying;
    }

    /// <param name="act">Returns what went wrong, or null.</param>
    private async Task Do(string status, Func<Task<string?>> act)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        HasProblem = false;
        Status = status;
        string? problem;

        try
        {
            problem = await act();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            problem = exception.Message;
        }

        IsBusy = false;
        HasProblem = problem != null;
        Status = problem ?? string.Empty;
        ShowSteps();
    }
}