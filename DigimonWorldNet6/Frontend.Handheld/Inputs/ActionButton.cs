using System;
using System.ComponentModel;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <param name="getText">What it does, which can change.</param>
/// <param name="parameter">What the command gets.</param>
public sealed class ActionButton(Func<string> getText, ICommand command, object? parameter = null) : BaseViewModel
{
    public ActionButton(string text, ICommand command, object? parameter = null)
        : this(() => text, command, parameter)
    {
    }

    /// <param name="source">Tells when the text changes.</param>
    public ActionButton(INotifyPropertyChanged source, Func<string> getText, ICommand command)
        : this(getText, command) => source.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Text));

    public string Text => getText();

    public ICommand Command { get; } = command;

    public object? Parameter { get; } = parameter;
}