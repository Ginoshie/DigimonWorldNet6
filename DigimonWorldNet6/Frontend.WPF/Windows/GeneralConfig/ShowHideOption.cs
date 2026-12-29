using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

/// <summary>A setting with the buttons "Show" and "Hide", or others with the same meaning.</summary>
public sealed class ShowHideOption : BaseViewModel, IConfigurationOption
{
    private readonly Action<bool> _apply;

    public ShowHideOption(string name, bool isShown, Action<bool> apply, string showText = "Show", string hideText = "Hide")
    {
        _apply = apply;
        Name = name;
        ShowText = showText;
        HideText = hideText;
        IsShown = isShown;
        ShowCommand = new CommandHandler(() => IsShown = true);
        HideCommand = new CommandHandler(() => IsShown = false);
    }

    public string Name { get; }

    public string ShowText { get; }

    public string HideText { get; }

    public bool IsShown
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(IsHidden));
        }
    }

    public bool IsHidden => !IsShown;

    public ICommand ShowCommand { get; }

    public ICommand HideCommand { get; }

    public void Apply() => _apply(IsShown);
}