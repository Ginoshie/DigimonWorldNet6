using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Enums;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>Andromon tells what to do and explains the map. He says a text once, and again when the user comes back to the page.</summary>
public sealed class AndromonNarratorViewModelComponent : BaseViewModel, IDisposable
{
    private readonly SpeakingSimulator _speakingSimulator = new();

    public AndromonNarratorViewModelComponent()
    {
        InstantDisplayCommand = new CommandHandler(_speakingSimulator.RequestInstantDisplay);
        RepeatIntroductionCommand = new CommandHandler(SpeakAgain);
    }

    public ICommand InstantDisplayCommand { get; }

    public ICommand RepeatIntroductionCommand { get; }

    /// <summary>What he has said so far.</summary>
    public string Text
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>What he says, also when he is not done yet.</summary>
    public string FullText { get; private set; } = string.Empty;

    public bool IsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    public void Say(string text)
    {
        IsShown = true;

        if (text == FullText)
        {
            return;
        }

        FullText = text;
        Text = string.Empty;
        _ = _speakingSimulator.SpeakAsync(text, output => Text = output, SpeechDelay.Short);
    }

    public void SpeakAgain() => _speakingSimulator.SpeakAgain();

    public void Hide() => IsShown = false;

    public void Dispose() => _speakingSimulator.Dispose();
}