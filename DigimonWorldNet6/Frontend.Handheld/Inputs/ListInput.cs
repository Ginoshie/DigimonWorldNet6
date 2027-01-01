using System;
using System.Collections.Generic;
using System.ComponentModel;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A choice from a list.</summary>
public sealed class ListInput : BaseViewModel
{
    private readonly Func<object?> _getter;
    private readonly Action<object> _setter;

    public ListInput(string label, IReadOnlyList<object> options, INotifyPropertyChanged source, Func<object?> getter, Action<object> setter)
    {
        _getter = getter;
        _setter = setter;
        Label = label;
        Options = options;
        source.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Selected));
    }

    /// <summary>Empty when the inputs around it already say what it is. The list then gets a row of its own.</summary>
    public string Label { get; }

    public bool ShowsLabel => Label.Length > 0;

    public IReadOnlyList<object> Options { get; }

    public object? Selected
    {
        get => _getter();
        set
        {
            // The list makes it null for a moment when it closes.
            if (value != null && !Equals(value, _getter()))
            {
                _setter(value);
                OnPropertyChanged();
            }
        }
    }
}