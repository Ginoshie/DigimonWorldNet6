using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A setting with a button for every choice.</summary>
public sealed class ChoiceInput : BaseViewModel, ISetting
{
    private readonly Func<bool> _isEnabled;

    /// <param name="choices">The text of each button, whether it is the current choice, and what it changes.</param>
    /// <param name="changed">Called after every change.</param>
    /// <param name="isEnabled">Null when it always can be changed.</param>
    public ChoiceInput(string label, IReadOnlyList<(string Text, Func<bool> IsSelected, Action Apply)> choices, Action changed, Func<bool>? isEnabled = null)
    {
        _isEnabled = isEnabled ?? (() => true);
        Label = label;
        Choices = choices.Select(choice => new Choice(choice.Text, choice.IsSelected, () =>
        {
            choice.Apply();
            changed();
        })).ToList();
    }

    public string Label { get; }

    public IReadOnlyList<Choice> Choices { get; }

    /// <summary>Two buttons are against each other, because one of them is always selected.</summary>
    public bool IsPair => Choices.Count == 2;

    public bool IsEnabled => _isEnabled();

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsEnabled));

        foreach (Choice choice in Choices)
        {
            choice.Refresh();
        }
    }
}