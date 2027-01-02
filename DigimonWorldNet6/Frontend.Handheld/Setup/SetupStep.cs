using System;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Setup;

/// <summary>Something the user has to do once. The first one that is not done opens by itself.</summary>
public sealed class SetupStep(string title, string text, string buttonText, Action act) : BaseViewModel
{
    public string Title { get; } = title;

    public string Text
    {
        get;
        set => SetField(ref field, value);
    } = text;

    public string ButtonText
    {
        get;
        set => SetField(ref field, value);
    } = buttonText;

    /// <summary>Whether the user can choose between the cores here.</summary>
    public bool HasCoreChoice { get; init; }

    public ICommand ActCommand { get; } = new CommandHandler(act);

    public bool IsDone
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>The first one that is not done. The others have to wait for it.</summary>
    public bool IsCurrent
    {
        get;
        set => SetField(ref field, value);
    }

    public bool IsOpen
    {
        get;
        set => SetField(ref field, value);
    }
}