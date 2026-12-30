using System;
using System.Windows.Input;

namespace DigimonWorld.Frontend.Common.ViewModelComponents;

public sealed class CommandHandler(Action action) : ICommand
{
    // It can always be executed.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter)
    {
        return true;
    }

    public void Execute(object? parameter)
    {
        action();
    }
}