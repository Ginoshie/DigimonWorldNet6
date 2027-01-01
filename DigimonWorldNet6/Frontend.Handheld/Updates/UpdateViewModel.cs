using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Setup;

namespace DigimonWorld.Frontend.Handheld.Updates;

/// <summary>Tells that there is a new version of the app, and installs it when the user wants that.</summary>
public sealed class UpdateViewModel : BaseViewModel
{
    private readonly AppUpdater? _updater;

    private Version? _newVersion;

    /// <param name="updater">Null where the app cannot update itself.</param>
    public UpdateViewModel(AppUpdater? updater)
    {
        _updater = updater;

        ShowCommand = new CommandHandler(Show);
        InstallCommand = new CommandHandler(Install);
        HideCommand = new CommandHandler(Hide);

        Check();
    }

    public ICommand ShowCommand { get; }

    public ICommand InstallCommand { get; }

    public ICommand HideCommand { get; }

    /// <summary>Whether there is a new version, and the user did not say no to it yet.</summary>
    public bool IsAvailable
    {
        get;
        private set => SetField(ref field, value);
    }

    public string AvailableText => $"Version {_newVersion} is available. Tap here to update.";

    public bool IsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>What Jijimon says, or Nanimon when it went wrong.</summary>
    public string Text
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>How far the download is.</summary>
    public string Status
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public bool IsAsking
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool IsBusy
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool HasProblem
    {
        get;
        private set => SetField(ref field, value);
    }

    private async void Check()
    {
        if (_updater == null || !Version.TryParse(HandheldPlatform.Version, out Version? current) || await _updater.FindLatestVersion() is not { } latest || latest <= current)
        {
            return;
        }

        _newVersion = latest;
        OnPropertyChanged(nameof(AvailableText));
        IsAvailable = true;
    }

    private void Show()
    {
        Text = $"Well well. . . what do we have here! A shiny new version {_newVersion} has arrived!\n\nYou're currently on {HandheldPlatform.Version}. Shall we fetch this update?\n\nThe app closes when the update is done, so open it again after that. Your settings stay the same.";
        HasProblem = false;
        IsAsking = true;
        IsShown = true;
    }

    private void Hide()
    {
        // It comes back with the next start of the app.
        IsAvailable = false;
        IsShown = false;
    }

    private async void Install()
    {
        if (IsBusy || _updater == null || _newVersion == null)
        {
            return;
        }

        IsAsking = false;
        IsBusy = true;
        Status = string.Empty;
        Text = "Hold on now, let me fetch that for you. . .\n\nThe app closes when the update is installed. If it does not come back by itself, just open it again.";

        try
        {
            await _updater.Install(_newVersion, new Progress<int>(percentage => Status = percentage < 100 ? $"Downloading: {percentage}%" : "Installing..."));
            IsShown = false;
        }
        catch (IOException exception)
        {
            Text = exception.Message;
            HasProblem = true;
        }

        IsBusy = false;

        // The window of Android that asks to confirm took the focus.
        RetroArchDevice.Current?.ReturnToGame();
    }
}