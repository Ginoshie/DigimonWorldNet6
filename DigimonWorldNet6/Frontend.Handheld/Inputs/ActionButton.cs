using System.Windows.Input;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <param name="Parameter">What the command gets.</param>
public sealed record ActionButton(string Text, ICommand Command, object? Parameter = null);