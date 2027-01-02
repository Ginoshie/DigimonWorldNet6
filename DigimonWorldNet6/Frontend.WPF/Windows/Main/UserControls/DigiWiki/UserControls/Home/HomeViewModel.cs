using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Home;

public class HomeViewModel : BaseViewModel
{
    private readonly Action _instantDisplay;

    public HomeViewModel(Action<string, Action<string>> speakShellmonTextAction, Action instantDisplay)
    {
        _instantDisplay = instantDisplay;
        
        SpeakIntroduction(speakShellmonTextAction);

        InstantDisplayCommand = new CommandHandler(InstantDisplay);
        RepeatIntroductionCommand = new CommandHandler(() => SpeakIntroduction(speakShellmonTextAction));
    }
    
    public ICommand InstantDisplayCommand { get; }

    public ICommand RepeatIntroductionCommand { get; }

    protected void SpeakShellmonTextAction(string speakShellmonText) => ShellmonText = speakShellmonText;

    protected void InstantDisplay() => _instantDisplay.Invoke();

    private void SpeakIntroduction(Action<string, Action<string>> speakShellmonTextAction) => speakShellmonTextAction(ShellmonDigiWikiNarratorText.HomeScreen.INTRO_TEXT, SpeakShellmonTextAction);

    public string ShellmonText
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;
}