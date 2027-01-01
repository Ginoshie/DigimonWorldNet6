using System;
using System.ComponentModel;
using System.Globalization;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>A number the user changes with the number pad.</summary>
/// <param name="hint">What it is. The allowed range at the end of it is left out.</param>
public sealed class NumberInput(string label, string hint, long minimum, long maximum, Func<long> getter, Action<long> setter) : BaseViewModel
{
    private readonly ILockableValue? _lockable;

    public NumberInput(string label, string hint, long minimum, long maximum, NumericMemoryValueViewModel value)
        : this(label, hint, minimum, maximum, () => value.Value, number => value.Value = (int)number, value)
    {
    }

    public NumberInput(string label, string hint, long minimum, long maximum, LongMemoryValueViewModel value)
        : this(label, hint, minimum, maximum, () => value.Value, number => value.Value = number, value)
    {
    }

    private NumberInput(string label, string hint, long minimum, long maximum, Func<long> getter, Action<long> setter, ILockableValue lockable)
        : this(label, hint, minimum, maximum, getter, setter)
    {
        _lockable = lockable;
        ((INotifyPropertyChanged)lockable).PropertyChanged += (_, _) => Refresh();
    }

    public string Label { get; } = label;

    /// <summary>Off when the title above it already says what it is. The number pad always shows it.</summary>
    public bool ShowsLabel { get; init; } = true;

    /// <summary>What it is.</summary>
    public string Hint { get; } = hint.Replace($"\n\n{GetRange(minimum, maximum)}", string.Empty);

    public string Range { get; } = GetRange(minimum, maximum);

    public long Minimum { get; } = minimum;

    public long Maximum { get; } = maximum;

    public bool CanBeLocked => _lockable != null;

    /// <summary>Keeps the game from changing it.</summary>
    public bool IsLocked
    {
        get => _lockable is { IsLocked: true };
        set
        {
            if (_lockable != null)
            {
                _lockable.IsLocked = value;
            }
        }
    }

    public long Value
    {
        get => getter();
        set
        {
            setter(value);
            Refresh();
        }
    }

    public string Text => Value.ToString(CultureInfo.InvariantCulture);

    public void Refresh()
    {
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(Text));
        OnPropertyChanged(nameof(IsLocked));
    }

    // The same text as in the tooltips of the cheat sheet.
    private static string GetRange(long minimum, long maximum) => $"Allowed range {minimum}–{maximum}.";
}