using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig.Dialogs;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig.UserControls;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig;

public class GeneralConfigWindowViewModel : BaseViewModel, IDisposable
{
    private readonly CompositeDisposable _disposables;
    private readonly Window _window;
    private readonly HomeConfigurationSection _homeConfigurationSection = new();
    private readonly MusicPlayerConfigurationSection _musicPlayerConfigurationSection = new();
    private readonly NarrationConfigurationSection _narrationConfigurationSection = new();
    private readonly EvolutionConfigurationSection _evolutionConfigurationSection = new();
    private readonly EmulatorLinkConfigurationSection _emulatorLinkConfigurationSection = new();
    private readonly TamerVisionConfigurationSection _tamerVisionConfigurationSection = new();

    private UserControl _currentSelectedSettingCategoryUserControl;

    public GeneralConfigWindowViewModel(Window window)
    {
        _window = window;

        SaveCommand = new CommandHandler(SaveConfiguration);
        CloseCommand = new CommandHandler(() => _window.Close());

        ShowHomeConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _homeConfigurationSection);
        ShowMusicPlayerConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _musicPlayerConfigurationSection);
        ShowNarrationConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _narrationConfigurationSection);
        ShowEvolutionConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _evolutionConfigurationSection);
        ShowEmulatorLinkConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _emulatorLinkConfigurationSection);
        ShowTamerVisionConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _tamerVisionConfigurationSection);

        SetNarratorModeSpeechCommand = new CommandHandler(() => SetNarratorMode(NarratorMode.Speech));
        SetNarratorModeInstantCommand = new CommandHandler(() => SetNarratorMode(NarratorMode.Instant));

        SetMuteOnCommand = new CommandHandler(() => SetMuteMode(MuteMode.Mute));
        SetMuteOffCommand = new CommandHandler(() => SetMuteMode(MuteMode.Unmuted));

        SetShuffleModeOnCommand = new CommandHandler(() => SetShuffleMode(ShuffleMode.Shuffle));
        SetShuffleModeOffCommand = new CommandHandler(() => SetShuffleMode(ShuffleMode.Chronological));

        SetRepeatModeSingleCommand = new CommandHandler(() => SetRepeatMode(RepeatMode.Single));
        SetRepeatModeAllCommand = new CommandHandler(() => SetRepeatMode(RepeatMode.All));

        SetPauseOnCloseCommand = new CommandHandler(() => SetOnCloseAction(MusicPlayerOnCloseAction.Pause));
        SetDoNothingOnCloseCommand = new CommandHandler(() => SetOnCloseAction(MusicPlayerOnCloseAction.Nothing));

        SetGameVariantDetectionAutoCommand = new CommandHandler(() => SetAutoDetect(true));
        SetGameVariantDetectionManualCommand = new CommandHandler(() => SetAutoDetect(false));
        SetEvolutionCalculatorModeOriginalCommand = new CommandHandler(() => SetEvolutionCalculatorBaseMode(GameVariant.Original));
        SetEvolutionCalculatorModeViceCommand = new CommandHandler(() => SetEvolutionCalculatorBaseMode(GameVariant.Vice));
        SetEvolutionCalculatorModeViceMyotismonEnabledCommand = new CommandHandler(() => SetVicePatch(GameVariant.MyotismonPatch, true));
        SetEvolutionCalculatorModeViceMyotismonDisabledCommand = new CommandHandler(() => SetVicePatch(GameVariant.MyotismonPatch, false));
        SetEvolutionCalculatorModeVicePanjyamonEnabledCommand = new CommandHandler(() => SetVicePatch(GameVariant.PanjyamonPatch, true));
        SetEvolutionCalculatorModeVicePanjyamonDisabledCommand = new CommandHandler(() => SetVicePatch(GameVariant.PanjyamonPatch, false));

        OpenEmulatorSelectorCommand = new CommandHandler(OpenEmulatorSelector);
        ReconnectEmulatorCommand = new CommandHandler(EmulatorLinkEventHub.SignalEmulatorReconnectRequested);
        SetEmulatorSyncModeAutoCommand = new CommandHandler(SetEmulatorSyncModeAuto);
        SetEmulatorSyncModeManualCommand = new CommandHandler(SetEmulatorSyncModeManual);

        SetTamerVisionShowEvoCommand = new CommandHandler(() => SetTamerVisionShowEvo(true));
        SetTamerVisionHideEvoCommand = new CommandHandler(() => SetTamerVisionShowEvo(false));
        SetTamerVisionEvoResultMaskNoneCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.None));
        SetTamerVisionEvoResultMaskBlurredCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.Blurred));
        SetTamerVisionEvoResultMaskDigiGuessCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.DigiGuess));
        SetTamerVisionEvoResultMaskAnonymousCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.Anonymous));

        _currentSelectedSettingCategoryUserControl = _homeConfigurationSection;

        _disposables = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorProcessNameChangedObservable.Subscribe(processName => SelectedEmulatorProcessName = processName),

            // The version follows the game while it is detected automatically.
            UserConfigurationManager.CurrentEvolutionCalculatorConfig
                .Skip(1)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => RaiseEvolutionCalculatorProperties())
        );

        LoadConfig();
    }

    #region UserControl Selection Properties

    public bool HomeConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(HomeConfigurationSection);
    public bool MusicPlayerConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(MusicPlayerConfigurationSection);
    public bool NarrationConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(NarrationConfigurationSection);
    public bool EvolutionConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(EvolutionConfigurationSection);
    public bool EmulatorLinkConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(EmulatorLinkConfigurationSection);
    public bool TamerVisionConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(TamerVisionConfigurationSection);

    #endregion

    #region Audio & Narration Properties

    public bool IsNarratorModeInstant
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool IsNarratorModeSpeech
    {
        get;
        private set => SetField(ref field, value);
    }

    public int Volume
    {
        get;
        set
        {
            SetField(ref field, value);
            UserConfigurationManager.SetVolume(field);
        }
    }

    public bool MuteIsOn
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool MuteIsOff
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool ShuffleModeIsOn
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool ShuffleModeIsOff
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool RepeatModeIsSingle
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool RepeatModeIsAll
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool PauseOnCloseWindow
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool DoNothingOnCloseWindow
    {
        get;
        private set => SetField(ref field, value);
    }

    #endregion

    #region Game Version Properties

    private static GameVariant CurrentGameVariant => UserConfigurationManager.EvolutionCalculatorConfig.GameVariant;

    public bool GameVariantIsAutoDetected => UserConfigurationManager.EvolutionCalculatorConfig.AutoDetectGameVariant;
    public bool GameVariantIsManual => !GameVariantIsAutoDetected;
    public bool EvolutionCalculatorModeIsOriginal => CurrentGameVariant.HasFlag(GameVariant.Original);
    public bool EvolutionCalculatorModeIsVice => CurrentGameVariant.HasFlag(GameVariant.Vice);
    public bool ViceMyotismonEnabled => EvolutionCalculatorModeIsVice && CurrentGameVariant.HasFlag(GameVariant.MyotismonPatch);
    public bool VicePanjyamonEnabled => EvolutionCalculatorModeIsVice && CurrentGameVariant.HasFlag(GameVariant.PanjyamonPatch);
    public bool ViceMyotismonDisabled => !ViceMyotismonEnabled;
    public bool VicePanjyamonDisabled => !VicePanjyamonEnabled;
    public bool ViceOptionsAreEnabled => GameVariantIsManual && EvolutionCalculatorModeIsVice;

    #endregion

    #region Tamer Vision Properties

    public bool TamerVisionShowEvo
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(TamerVisionHideEvo));
        }
    }

    public bool TamerVisionHideEvo => !TamerVisionShowEvo;

    public bool TamerVisionEvoResultMaskIsNone
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool TamerVisionEvoResultMaskIsBlurred
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool TamerVisionEvoResultMaskIsDigiGuess
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool TamerVisionEvoResultMaskIsAnonymous
    {
        get;
        private set => SetField(ref field, value);
    }

    #endregion

    #region Current UserControl

    public UserControl CurrentSelectedSettingCategoryUserControl
    {
        get => _currentSelectedSettingCategoryUserControl;
        private set
        {

            SetField(ref _currentSelectedSettingCategoryUserControl, value);

            OnPropertyChanged(nameof(HomeConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(MusicPlayerConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(NarrationConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(EvolutionConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(EmulatorLinkConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(TamerVisionConfigurationSectionIsSelected));
        }
    }

    #endregion

    #region Commands

    public ICommand SaveCommand { get; }
    public ICommand CloseCommand { get; }
    public ICommand ShowHomeConfigurationSectionCommand { get; }
    public ICommand ShowMusicPlayerConfigurationSectionCommand { get; }
    public ICommand ShowNarrationConfigurationSectionCommand { get; }
    public ICommand ShowEvolutionConfigurationSectionCommand { get; }
    public ICommand ShowEmulatorLinkConfigurationSectionCommand { get; }
    public ICommand ShowTamerVisionConfigurationSectionCommand { get; }
    public ICommand SetNarratorModeSpeechCommand { get; }
    public ICommand SetNarratorModeInstantCommand { get; }
    public ICommand SetMuteOnCommand { get; }
    public ICommand SetMuteOffCommand { get; }
    public ICommand SetShuffleModeOnCommand { get; }
    public ICommand SetShuffleModeOffCommand { get; }
    public ICommand SetRepeatModeSingleCommand { get; }
    public ICommand SetRepeatModeAllCommand { get; }
    public ICommand SetPauseOnCloseCommand { get; }
    public ICommand SetDoNothingOnCloseCommand { get; }
    public ICommand SetGameVariantDetectionAutoCommand { get; }
    public ICommand SetGameVariantDetectionManualCommand { get; }
    public ICommand SetEvolutionCalculatorModeOriginalCommand { get; }
    public ICommand SetEvolutionCalculatorModeViceCommand { get; }
    public ICommand SetEvolutionCalculatorModeViceMyotismonEnabledCommand { get; }
    public ICommand SetEvolutionCalculatorModeViceMyotismonDisabledCommand { get; }
    public ICommand SetEvolutionCalculatorModeVicePanjyamonEnabledCommand { get; }
    public ICommand SetEvolutionCalculatorModeVicePanjyamonDisabledCommand { get; }
    public ICommand OpenEmulatorSelectorCommand { get; }
    public ICommand ReconnectEmulatorCommand { get; }
    public ICommand SetEmulatorSyncModeAutoCommand { get; }
    public ICommand SetEmulatorSyncModeManualCommand { get; }
    public ICommand SetTamerVisionShowEvoCommand { get; }
    public ICommand SetTamerVisionHideEvoCommand { get; }
    public ICommand SetTamerVisionEvoResultMaskNoneCommand { get; }
    public ICommand SetTamerVisionEvoResultMaskBlurredCommand { get; }
    public ICommand SetTamerVisionEvoResultMaskDigiGuessCommand { get; }
    public ICommand SetTamerVisionEvoResultMaskAnonymousCommand { get; }

    #endregion

    #region Methods

    private void SetNarratorMode(NarratorMode mode)
    {
        IsNarratorModeSpeech = mode == NarratorMode.Speech;
        IsNarratorModeInstant = mode == NarratorMode.Instant;

        UserConfigurationManager.SetNarratorMode(mode);
    }

    private void SetMuteMode(MuteMode mode)
    {
        MuteIsOn = mode == MuteMode.Mute;
        MuteIsOff = mode == MuteMode.Unmuted;
    }

    private void SetShuffleMode(ShuffleMode mode)
    {
        ShuffleModeIsOn = mode == ShuffleMode.Shuffle;
        ShuffleModeIsOff = mode == ShuffleMode.Chronological;
    }

    private void SetRepeatMode(RepeatMode mode)
    {
        RepeatModeIsSingle = mode == RepeatMode.Single;
        RepeatModeIsAll = mode == RepeatMode.All;
    }

    private void SetOnCloseAction(MusicPlayerOnCloseAction action)
    {
        PauseOnCloseWindow = action == MusicPlayerOnCloseAction.Pause;
        DoNothingOnCloseWindow = action == MusicPlayerOnCloseAction.Nothing;
    }

    private void SetAutoDetect(bool autoDetect) => UserConfigurationManager.SetAutoDetectGameVariant(autoDetect);

    private void SetEvolutionCalculatorBaseMode(GameVariant baseMode)
    {
        if (baseMode != GameVariant.Original && baseMode != GameVariant.Vice)
        {
            throw new ArgumentException("Only Original or Vice are valid base modes.");
        }

        GameVariant variant = CurrentGameVariant & ~(GameVariant.Original | GameVariant.Vice) | baseMode;

        if (baseMode != GameVariant.Vice)
        {
            variant &= ~(GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch);
        }

        UserConfigurationManager.SetEvolutionCalculatorMode(variant);
    }

    private void SetVicePatch(GameVariant patch, bool enabled)
    {
        if (!EvolutionCalculatorModeIsVice)
        {
            return;
        }

        UserConfigurationManager.SetEvolutionCalculatorMode(enabled ? CurrentGameVariant | patch : CurrentGameVariant & ~patch);
    }

    private void RaiseEvolutionCalculatorProperties()
    {
        OnPropertyChanged(nameof(GameVariantIsAutoDetected));
        OnPropertyChanged(nameof(GameVariantIsManual));
        OnPropertyChanged(nameof(EvolutionCalculatorModeIsOriginal));
        OnPropertyChanged(nameof(EvolutionCalculatorModeIsVice));
        OnPropertyChanged(nameof(ViceMyotismonEnabled));
        OnPropertyChanged(nameof(VicePanjyamonEnabled));
        OnPropertyChanged(nameof(ViceMyotismonDisabled));
        OnPropertyChanged(nameof(VicePanjyamonDisabled));
        OnPropertyChanged(nameof(ViceOptionsAreEnabled));
    }

    private void SetTamerVisionShowEvo(bool show)
    {
        TamerVisionShowEvo = show;

        UserConfigurationManager.SetTamerVisionShowEvo(show);
    }

    private void SetTamerVisionEvoResultMask(EvoResultMask mask)
    {
        TamerVisionEvoResultMaskIsNone = mask == EvoResultMask.None;
        TamerVisionEvoResultMaskIsBlurred = mask == EvoResultMask.Blurred;
        TamerVisionEvoResultMaskIsDigiGuess = mask == EvoResultMask.DigiGuess;
        TamerVisionEvoResultMaskIsAnonymous = mask == EvoResultMask.Anonymous;

        UserConfigurationManager.SetTamerVisionEvoResultMask(mask);
    }

    private void LoadConfig()
    {
        MusicPlayerConfig musicPlayerConfig = UserConfigurationManager.MusicPlayerConfig;
        Volume = musicPlayerConfig.Volume;
        SetMuteMode(musicPlayerConfig.MuteMode);
        SetShuffleMode(musicPlayerConfig.ShuffleMode);
        SetRepeatMode(musicPlayerConfig.RepeatMode);
        SetOnCloseAction(musicPlayerConfig.OnCloseAction);

        IsNarratorModeSpeech = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode == NarratorMode.Speech;
        IsNarratorModeInstant = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode == NarratorMode.Instant;

        EmulatorModeIsAuto = UserConfigurationManager.EmulatorLinkConfig.EmulatorLinkSyncMode == EmulatorLinkSyncMode.Auto;
        SelectedEmulatorProcessName = UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName;

        TamerVisionConfig tamerVisionConfig = UserConfigurationManager.TamerVisionConfig;
        TamerVisionShowEvo = tamerVisionConfig.ShowEvo;
        TamerVisionEvoResultMaskIsNone = tamerVisionConfig.EvoResultMask == EvoResultMask.None;
        TamerVisionEvoResultMaskIsBlurred = tamerVisionConfig.EvoResultMask == EvoResultMask.Blurred;
        TamerVisionEvoResultMaskIsDigiGuess = tamerVisionConfig.EvoResultMask == EvoResultMask.DigiGuess;
        TamerVisionEvoResultMaskIsAnonymous = tamerVisionConfig.EvoResultMask == EvoResultMask.Anonymous;
    }

    private void SaveConfiguration()
    {
        UserConfigurationManager.SetNarratorMode(IsNarratorModeSpeech ? NarratorMode.Speech : NarratorMode.Instant);
        UserConfigurationManager.SetMuteIsOn(MuteIsOn ? MuteMode.Mute : MuteMode.Unmuted);
        UserConfigurationManager.SetShuffleModeIsOn(ShuffleModeIsOn ? ShuffleMode.Shuffle : ShuffleMode.Chronological);
        UserConfigurationManager.SetRepeatModeIsSingle(RepeatModeIsSingle ? RepeatMode.Single : RepeatMode.All);
        UserConfigurationManager.SetOnCloseAction(PauseOnCloseWindow ? MusicPlayerOnCloseAction.Pause : MusicPlayerOnCloseAction.Nothing);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorModeIsAuto ? EmulatorLinkSyncMode.Auto : EmulatorLinkSyncMode.Manual);
        UserConfigurationManager.SetTamerVisionShowEvo(TamerVisionShowEvo);
        UserConfigurationManager.SetTamerVisionEvoResultMask(
            TamerVisionEvoResultMaskIsBlurred ? EvoResultMask.Blurred :
            TamerVisionEvoResultMaskIsDigiGuess ? EvoResultMask.DigiGuess :
            TamerVisionEvoResultMaskIsAnonymous ? EvoResultMask.Anonymous :
            EvoResultMask.None);
        UserConfigurationManager.SaveConfiguration();
    }

    private void OpenEmulatorSelector()
    {
        EmulatorProcessPickerDialog dialog = new()
        {
            Owner = _window
        };

        EmulatorProcessPickerViewModel vm = new(dialog);

        dialog.DataContext = vm;

        dialog.ShowDialog();
    }

    private void SetEmulatorSyncModeAuto()
    {
        EmulatorModeIsAuto = true;

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
    }

    private void SetEmulatorSyncModeManual()
    {
        EmulatorModeIsAuto = false;

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
    }

    #endregion

    #region Emulator Link Properties

    public bool EmulatorModeIsAuto
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(EmulatorModeIsManual));
        }
    }

    public bool EmulatorModeIsManual => !EmulatorModeIsAuto;

    public string SelectedEmulatorProcessName
    {
        get;
        private set => SetField(ref field, value);
    } = null!;

    #endregion

    public void Dispose() => _disposables.Dispose();
}