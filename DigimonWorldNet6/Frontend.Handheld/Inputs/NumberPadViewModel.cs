using System.Globalization;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Inputs;

/// <summary>The keyboard of Android would take the focus from the game, which stops it. So the app has this instead.</summary>
public sealed class NumberPadViewModel : BaseViewModel
{
    private bool _startsOver;

    public NumberPadViewModel()
    {
        PressCommand = new RelayCommand<string>(Press);
        SaveCommand = new CommandHandler(Save);
        CancelCommand = new CommandHandler(() => Input = null);
    }

    public ICommand PressCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    /// <summary>What is being changed. Null when the number pad is closed.</summary>
    public NumberInput? Input
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(IsShown));
            OnPropertyChanged(nameof(AllowsNegative));
            OnPropertyChanged(nameof(IsValid));
            OnPropertyChanged(nameof(RangeIsShown));
        }
    }

    public bool IsShown => Input != null;

    public bool AllowsNegative => Input is { Minimum: < 0 };

    public string Text
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(IsValid));
            OnPropertyChanged(nameof(RangeIsShown));
        }
    } = string.Empty;

    public bool IsValid => Input != null && long.TryParse(Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value) && value >= Input.Minimum && value <= Input.Maximum;

    /// <summary>Only for a wrong number, so not while the user still has to type one.</summary>
    public bool RangeIsShown => Input != null && !IsValid && Text is not ("" or "-");

    public void Open(NumberInput input)
    {
        Input = input;
        Text = input.Text;
        // The first digit replaces the old number.
        _startsOver = true;
    }

    private void Press(string? key)
    {
        switch (key)
        {
            case "back":
                Text = Text.Length > 0 ? Text[..^1] : Text;
                break;
            case "minus":
                Text = Text.StartsWith('-') ? Text[1..] : "-" + Text;
                break;
            default:
                Text = _startsOver || Text == "0" ? key! : Text.Length < 12 ? Text + key : Text;
                break;
        }

        _startsOver = false;
    }

    private void Save()
    {
        if (!IsValid)
        {
            return;
        }

        Input!.Value = long.Parse(Text, CultureInfo.InvariantCulture);
        Input = null;
    }
}