using DigimonWorld.Frontend.Common.ViewModelComponents;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.WPF.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Dialogs;

public class JijimonYesNoDialogViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly SpeakingSimulator _speakingSimulator = new();
    private readonly JijimonYesNoDialog _dialog;

    public JijimonYesNoDialogViewModel(string message, JijimonYesNoDialog dialog)
    {
        FullMessage = message;
        _dialog = dialog;
        YesCommand = new CommandHandler(OnYes);
        InstantDisplayCommand = new CommandHandler(_speakingSimulator.RequestInstantDisplay);
        _ = _speakingSimulator.SpeakAsync(message, text => Message = text);
    }

    /// <summary>What he has said so far.</summary>
    public string Message
    {
        get;
        private set
        {
            if (field != value)
            {
                field = value;
                OnPropertyChanged();
            }
        }
    } = string.Empty;

    /// <summary>Keeps room for the whole text, so the window does not grow while he talks.</summary>
    public string FullMessage { get; }

    public bool ButtonsVisible
    {
        get;
        private set
        {
            if (field != value)
            {
                field = value;
                OnPropertyChanged();
            }
        }
    } = true;

    public ICommand YesCommand { get; }
    public ICommand InstantDisplayCommand { get; }

    private void OnYes()
    {
        _dialog.Result = true;
        _dialog.Close();
    }

    public void HideButtons()
    {
        ButtonsVisible = false;
    }

    public void Dispose() => _speakingSimulator.Dispose();

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}