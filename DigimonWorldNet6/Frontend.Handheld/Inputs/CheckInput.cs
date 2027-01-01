using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A setting that is on or off, with a check box.</summary>
/// <param name="isEnabled">Null when it always can be changed.</param>
public sealed class CheckInput(string label, Func<bool> isChecked, Action<bool> set, Func<bool>? isEnabled = null) : BaseViewModel, ISetting
{
    public string Label { get; } = label;

    public bool IsChecked => isChecked();

    public bool IsEnabled => isEnabled?.Invoke() ?? true;

    public ICommand ToggleCommand { get; } = new CommandHandler(() => set(!isChecked()));

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsEnabled));
        OnPropertyChanged(nameof(IsChecked));
    }
}