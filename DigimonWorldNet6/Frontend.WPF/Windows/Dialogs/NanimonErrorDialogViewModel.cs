using System;
using System.Diagnostics;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Services;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Dialogs;

public class NanimonErrorDialogViewModel : BaseViewModel, IDisposable
{
    private readonly SpeakingSimulator _speakingSimulator = new();

    public NanimonErrorDialogViewModel(string narratorName, string message, string? linkUrl = null)
    {
        NarratorName = narratorName;
        FullMessage = message;
        LinkUrl = linkUrl;
        HasLink = !string.IsNullOrEmpty(linkUrl);
        OpenLinkCommand = new CommandHandler(OpenLink);
        InstantDisplayCommand = new CommandHandler(_speakingSimulator.RequestInstantDisplay);
        SoundService.PlaySfx("nani.mp3");
        _ = _speakingSimulator.SpeakAsync(message, text => Message = text);
    }

    public string NarratorName { get; }

    /// <summary>What he has said so far.</summary>
    public string Message
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>Keeps room for the whole text, so the window does not grow while he talks.</summary>
    public string FullMessage { get; }

    public string? LinkUrl { get; }
    public bool HasLink { get; }
    public ICommand OpenLinkCommand { get; }
    public ICommand InstantDisplayCommand { get; }

    public void Dispose() => _speakingSimulator.Dispose();

    private void OpenLink()
    {
        if (!string.IsNullOrEmpty(LinkUrl))
        {
            Process.Start(new ProcessStartInfo(LinkUrl) { UseShellExecute = true });
        }
    }
}