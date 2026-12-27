using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using Shared.Configuration;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

/// <summary>A setting with the buttons "Show" and "Hide". <see cref="Apply"/> writes the choice to the configuration.</summary>
public sealed class ShowHideOption : BaseViewModel
{
    private readonly Action<DigiRadarConfig, bool> _apply;

    public ShowHideOption(string name, bool isShown, Action<DigiRadarConfig, bool> apply)
    {
        _apply = apply;
        Name = name;
        IsShown = isShown;
        ShowCommand = new CommandHandler(() => IsShown = true);
        HideCommand = new CommandHandler(() => IsShown = false);
    }

    public string Name { get; }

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

    public void Apply(DigiRadarConfig config) => _apply(config, IsShown);
}