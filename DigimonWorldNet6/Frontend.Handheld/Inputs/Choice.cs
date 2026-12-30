using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

public sealed class Choice(string text, Func<bool> isSelected, Action select) : BaseViewModel
{
    public string Text { get; } = text;

    public bool IsSelected => isSelected();

    public ICommand SelectCommand { get; } = new CommandHandler(select);

    public void Refresh() => OnPropertyChanged(nameof(IsSelected));
}