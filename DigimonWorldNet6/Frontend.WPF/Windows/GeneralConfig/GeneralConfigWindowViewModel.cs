using System;
using System.Collections.Generic;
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

/// <summary>Holds the choices of the user, and only applies them when they are saved.</summary>
public class GeneralConfigWindowViewModel : BaseViewModel, IDisposable
{
    private readonly CompositeDisposable _disposables;
    private readonly Window _window;
    private readonly HomeConfigurationSection _homeConfigurationSection = new();
    private readonly GeneralConfigurationSection _generalConfigurationSection = new();
    private readonly MusicPlayerConfigurationSection _musicPlayerConfigurationSection = new();
    private readonly NarrationConfigurationSection _narrationConfigurationSection = new();
    private readonly EvolutionConfigurationSection _evolutionConfigurationSection = new();
    private readonly EmulatorLinkConfigurationSection _emulatorLinkConfigurationSection = new();
    private readonly TamerVisionConfigurationSection _tamerVisionConfigurationSection = new();
    private readonly DigiRadarConfigurationSection _digiRadarConfigurationSection = new();

    private GameVariant _gameVariant;
    private UserControl _currentSelectedSettingCategoryUserControl;

    public GeneralConfigWindowViewModel(Window window)
    {
        _window = window;

        SaveCommand = new CommandHandler(SaveConfiguration);
        CloseCommand = new CommandHandler(() => _window.Close());

        ShowHomeConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _homeConfigurationSection);
        ShowGeneralConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _generalConfigurationSection);
        ShowMusicPlayerConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _musicPlayerConfigurationSection);
        ShowNarrationConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _narrationConfigurationSection);
        ShowEvolutionConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _evolutionConfigurationSection);
        ShowEmulatorLinkConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _emulatorLinkConfigurationSection);
        ShowTamerVisionConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _tamerVisionConfigurationSection);
        ShowDigiRadarConfigurationSectionCommand = new CommandHandler(() => CurrentSelectedSettingCategoryUserControl = _digiRadarConfigurationSection);

        SetSlideSpeedSlowCommand = new CommandHandler(() => SlideSpeed = SlideSpeed.Slow);
        SetSlideSpeedMediumCommand = new CommandHandler(() => SlideSpeed = SlideSpeed.Medium);
        SetSlideSpeedFastCommand = new CommandHandler(() => SlideSpeed = SlideSpeed.Fast);
        SetSlideSpeedInstantCommand = new CommandHandler(() => SlideSpeed = SlideSpeed.Instant);

        SetStartPageEvolutionCalculatorCommand = new CommandHandler(() => StartPage = StartPage.EvolutionCalculator);
        SetStartPageDigiWikiCommand = new CommandHandler(() => StartPage = StartPage.DigiWiki);
        SetStartPageTamerVisionCommand = new CommandHandler(() => StartPage = StartPage.TamerVision);
        SetStartPageEvoTreeCommand = new CommandHandler(() => StartPage = StartPage.EvoTree);
        SetStartPageDigiRadarCommand = new CommandHandler(() => StartPage = StartPage.DigiRadar);
        SetStartPageCheatSheetCommand = new CommandHandler(() => StartPage = StartPage.CheatSheet);
        SetStartPageTrainingCommand = new CommandHandler(() => StartPage = StartPage.Training);

        SetNarratorModeSpeechCommand = new CommandHandler(() => SetNarratorMode(NarratorMode.Speech));
        SetNarratorModeInstantCommand = new CommandHandler(() => SetNarratorMode(NarratorMode.Instant));

        SetMuteOnCommand = new CommandHandler(() => MuteIsOn = true);
        SetMuteOffCommand = new CommandHandler(() => MuteIsOn = false);

        SetShuffleModeOnCommand = new CommandHandler(() => ShuffleModeIsOn = true);
        SetShuffleModeOffCommand = new CommandHandler(() => ShuffleModeIsOn = false);

        SetRepeatModeSingleCommand = new CommandHandler(() => RepeatModeIsSingle = true);
        SetRepeatModeAllCommand = new CommandHandler(() => RepeatModeIsSingle = false);

        SetPauseOnCloseCommand = new CommandHandler(() => PauseOnCloseWindow = true);
        SetDoNothingOnCloseCommand = new CommandHandler(() => PauseOnCloseWindow = false);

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
        SetEmulatorSyncModeAutoCommand = new CommandHandler(() => EmulatorModeIsAuto = true);
        SetEmulatorSyncModeManualCommand = new CommandHandler(() => EmulatorModeIsAuto = false);

        SetTamerVisionShowEvoCommand = new CommandHandler(() => TamerVisionShowEvo = true);
        SetTamerVisionHideEvoCommand = new CommandHandler(() => TamerVisionShowEvo = false);
        SetTamerVisionEvoResultMaskNoneCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.None));
        SetTamerVisionEvoResultMaskBlurredCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.Blurred));
        SetTamerVisionEvoResultMaskDigiGuessCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.DigiGuess));
        SetTamerVisionEvoResultMaskAnonymousCommand = new CommandHandler(() => SetTamerVisionEvoResultMask(EvoResultMask.Anonymous));

        DigiRadarConfig digiRadarConfig = UserConfigurationManager.DigiRadarConfig;
        DigiRadarOptions =
        [
            new ShowHideOption("Player:", digiRadarConfig.ShowPlayer, isShown => digiRadarConfig.ShowPlayer = isShown),
            new ShowHideOption("Items:", digiRadarConfig.ShowItems, isShown => digiRadarConfig.ShowItems = isShown),
            new ShowHideOption("Recruits:", digiRadarConfig.ShowRecruits, isShown => digiRadarConfig.ShowRecruits = isShown),
            new ShowHideOption("Residents:", digiRadarConfig.ShowResidents, isShown => digiRadarConfig.ShowResidents = isShown),
            new ShowHideOption("Missing residents:", digiRadarConfig.ShowUnrecruitedResidents, isShown => digiRadarConfig.ShowUnrecruitedResidents = isShown),
            new ShowHideOption("Enemies:", digiRadarConfig.ShowEnemies, isShown => digiRadarConfig.ShowEnemies = isShown),
            new TickBoxesOption("Labels on map:",
            [
                new TickBoxOption("Items", digiRadarConfig.ShowItemLabels, isTicked => digiRadarConfig.ShowItemLabels = isTicked),
                new TickBoxOption("Recruits", digiRadarConfig.ShowRecruitLabels, isTicked => digiRadarConfig.ShowRecruitLabels = isTicked),
                new TickBoxOption("Residents", digiRadarConfig.ShowResidentLabels, isTicked => digiRadarConfig.ShowResidentLabels = isTicked),
                new TickBoxOption("Enemies", digiRadarConfig.ShowEnemyLabels, isTicked => digiRadarConfig.ShowEnemyLabels = isTicked)
            ]),
            new ShowHideOption("Spawn chances:", digiRadarConfig.ShowPercentages, isShown => digiRadarConfig.ShowPercentages = isShown),
            new ShowHideOption("Learnable moves:", digiRadarConfig.ShowLearnableMoves, isShown => digiRadarConfig.ShowLearnableMoves = isShown),
            new ShowHideOption("Unlearnable moves:", digiRadarConfig.ShowUnlearnableMoves, isShown => digiRadarConfig.ShowUnlearnableMoves = isShown),
            new ShowHideOption("Walking routes:", digiRadarConfig.ShowRoutes, isShown => digiRadarConfig.ShowRoutes = isShown),
            new ShowHideOption("Sync screen:", digiRadarConfig.SyncScreen, isOn => digiRadarConfig.SyncScreen = isOn, "ON", "OFF")
        ];

        _currentSelectedSettingCategoryUserControl = _homeConfigurationSection;

        _disposables = new CompositeDisposable(
            // The version follows the game while it is detected automatically.
            UserConfigurationManager.CurrentEvolutionCalculatorConfig
                .Skip(1)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => FollowDetectedGameVariant())
        );

        LoadConfig();
    }

    #region UserControl Selection Properties

    public bool HomeConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(HomeConfigurationSection);
    public bool GeneralConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(GeneralConfigurationSection);
    public bool MusicPlayerConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(MusicPlayerConfigurationSection);
    public bool NarrationConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(NarrationConfigurationSection);
    public bool EvolutionConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(EvolutionConfigurationSection);
    public bool EmulatorLinkConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(EmulatorLinkConfigurationSection);
    public bool TamerVisionConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(TamerVisionConfigurationSection);
    public bool DigiRadarConfigurationSectionIsSelected => CurrentSelectedSettingCategoryUserControl.GetType() == typeof(DigiRadarConfigurationSection);

    #endregion

    #region General Properties

    private SlideSpeed SlideSpeed
    {
        get;
        set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(SlideSpeedIsSlow));
            OnPropertyChanged(nameof(SlideSpeedIsMedium));
            OnPropertyChanged(nameof(SlideSpeedIsFast));
            OnPropertyChanged(nameof(SlideSpeedIsInstant));
        }
    }

    public bool SlideSpeedIsSlow => SlideSpeed == SlideSpeed.Slow;
    public bool SlideSpeedIsMedium => SlideSpeed == SlideSpeed.Medium;
    public bool SlideSpeedIsFast => SlideSpeed == SlideSpeed.Fast;
    public bool SlideSpeedIsInstant => SlideSpeed == SlideSpeed.Instant;

    private StartPage StartPage
    {
        get;
        set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(StartPageIsEvolutionCalculator));
            OnPropertyChanged(nameof(StartPageIsDigiWiki));
            OnPropertyChanged(nameof(StartPageIsTamerVision));
            OnPropertyChanged(nameof(StartPageIsEvoTree));
            OnPropertyChanged(nameof(StartPageIsDigiRadar));
            OnPropertyChanged(nameof(StartPageIsCheatSheet));
            OnPropertyChanged(nameof(StartPageIsTraining));
        }
    }

    public bool StartPageIsEvolutionCalculator => StartPage == StartPage.EvolutionCalculator;
    public bool StartPageIsDigiWiki => StartPage == StartPage.DigiWiki;
    public bool StartPageIsTamerVision => StartPage == StartPage.TamerVision;
    public bool StartPageIsEvoTree => StartPage == StartPage.EvoTree;
    public bool StartPageIsDigiRadar => StartPage == StartPage.DigiRadar;
    public bool StartPageIsCheatSheet => StartPage == StartPage.CheatSheet;
    public bool StartPageIsTraining => StartPage == StartPage.Training;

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
        set => SetField(ref field, value);
    }

    public bool MuteIsOn
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(MuteIsOff));
        }
    }

    public bool MuteIsOff => !MuteIsOn;

    public bool ShuffleModeIsOn
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(ShuffleModeIsOff));
        }
    }

    public bool ShuffleModeIsOff => !ShuffleModeIsOn;

    public bool RepeatModeIsSingle
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(RepeatModeIsAll));
        }
    }

    public bool RepeatModeIsAll => !RepeatModeIsSingle;

    public bool PauseOnCloseWindow
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(DoNothingOnCloseWindow));
        }
    }

    public bool DoNothingOnCloseWindow => !PauseOnCloseWindow;

    #endregion

    #region Game Version Properties

    public bool GameVariantIsAutoDetected { get; private set; }
    public bool GameVariantIsManual => !GameVariantIsAutoDetected;
    public bool EvolutionCalculatorModeIsOriginal => _gameVariant.HasFlag(GameVariant.Original);
    public bool EvolutionCalculatorModeIsVice => _gameVariant.HasFlag(GameVariant.Vice);
    public bool ViceMyotismonEnabled => EvolutionCalculatorModeIsVice && _gameVariant.HasFlag(GameVariant.MyotismonPatch);
    public bool VicePanjyamonEnabled => EvolutionCalculatorModeIsVice && _gameVariant.HasFlag(GameVariant.PanjyamonPatch);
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

    #region Digi-Radar Properties

    public IReadOnlyList<IConfigurationOption> DigiRadarOptions { get; }

    #endregion

    #region Current UserControl

    public UserControl CurrentSelectedSettingCategoryUserControl
    {
        get => _currentSelectedSettingCategoryUserControl;
        private set
        {

            SetField(ref _currentSelectedSettingCategoryUserControl, value);

            OnPropertyChanged(nameof(HomeConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(GeneralConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(MusicPlayerConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(NarrationConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(EvolutionConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(EmulatorLinkConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(TamerVisionConfigurationSectionIsSelected));
            OnPropertyChanged(nameof(DigiRadarConfigurationSectionIsSelected));
        }
    }

    #endregion

    #region Commands

    public ICommand SaveCommand { get; }
    public ICommand CloseCommand { get; }
    public ICommand ShowHomeConfigurationSectionCommand { get; }
    public ICommand ShowGeneralConfigurationSectionCommand { get; }
    public ICommand ShowMusicPlayerConfigurationSectionCommand { get; }
    public ICommand ShowNarrationConfigurationSectionCommand { get; }
    public ICommand ShowEvolutionConfigurationSectionCommand { get; }
    public ICommand ShowEmulatorLinkConfigurationSectionCommand { get; }
    public ICommand ShowTamerVisionConfigurationSectionCommand { get; }
    public ICommand ShowDigiRadarConfigurationSectionCommand { get; }
    public ICommand SetSlideSpeedSlowCommand { get; }
    public ICommand SetSlideSpeedMediumCommand { get; }
    public ICommand SetSlideSpeedFastCommand { get; }
    public ICommand SetSlideSpeedInstantCommand { get; }
    public ICommand SetStartPageEvolutionCalculatorCommand { get; }
    public ICommand SetStartPageDigiWikiCommand { get; }
    public ICommand SetStartPageTamerVisionCommand { get; }
    public ICommand SetStartPageEvoTreeCommand { get; }
    public ICommand SetStartPageDigiRadarCommand { get; }
    public ICommand SetStartPageCheatSheetCommand { get; }
    public ICommand SetStartPageTrainingCommand { get; }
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
    }

    private void SetAutoDetect(bool autoDetect)
    {
        GameVariantIsAutoDetected = autoDetect;

        FollowDetectedGameVariant();
    }

    private void FollowDetectedGameVariant()
    {
        if (GameVariantIsAutoDetected)
        {
            _gameVariant = UserConfigurationManager.EvolutionCalculatorConfig.GameVariant;
        }

        RaiseEvolutionCalculatorProperties();
    }

    private void SetEvolutionCalculatorBaseMode(GameVariant baseMode)
    {
        if (baseMode != GameVariant.Original && baseMode != GameVariant.Vice)
        {
            throw new ArgumentException("Only Original or Vice are valid base modes.");
        }

        GameVariant variant = _gameVariant & ~(GameVariant.Original | GameVariant.Vice) | baseMode;

        if (baseMode != GameVariant.Vice)
        {
            variant &= ~(GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch);
        }

        _gameVariant = variant;

        RaiseEvolutionCalculatorProperties();
    }

    private void SetVicePatch(GameVariant patch, bool enabled)
    {
        if (!EvolutionCalculatorModeIsVice)
        {
            return;
        }

        _gameVariant = enabled ? _gameVariant | patch : _gameVariant & ~patch;

        RaiseEvolutionCalculatorProperties();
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

    private void SetTamerVisionEvoResultMask(EvoResultMask mask)
    {
        TamerVisionEvoResultMaskIsNone = mask == EvoResultMask.None;
        TamerVisionEvoResultMaskIsBlurred = mask == EvoResultMask.Blurred;
        TamerVisionEvoResultMaskIsDigiGuess = mask == EvoResultMask.DigiGuess;
        TamerVisionEvoResultMaskIsAnonymous = mask == EvoResultMask.Anonymous;
    }

    private void LoadConfig()
    {
        SlideSpeed = UserConfigurationManager.GeneralConfig.SlideSpeed;
        StartPage = UserConfigurationManager.GeneralConfig.StartPage;

        MusicPlayerConfig musicPlayerConfig = UserConfigurationManager.MusicPlayerConfig;
        Volume = musicPlayerConfig.Volume;
        MuteIsOn = musicPlayerConfig.MuteMode == MuteMode.Mute;
        ShuffleModeIsOn = musicPlayerConfig.ShuffleMode == ShuffleMode.Shuffle;
        RepeatModeIsSingle = musicPlayerConfig.RepeatMode == RepeatMode.Single;
        PauseOnCloseWindow = musicPlayerConfig.OnCloseAction == MusicPlayerOnCloseAction.Pause;

        SetNarratorMode(UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode);

        _gameVariant = UserConfigurationManager.EvolutionCalculatorConfig.GameVariant;
        GameVariantIsAutoDetected = UserConfigurationManager.EvolutionCalculatorConfig.AutoDetectGameVariant;

        EmulatorModeIsAuto = UserConfigurationManager.EmulatorLinkConfig.EmulatorLinkSyncMode == EmulatorLinkSyncMode.Auto;
        SelectedEmulatorProcessName = UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName;

        TamerVisionShowEvo = UserConfigurationManager.TamerVisionConfig.ShowEvo;
        SetTamerVisionEvoResultMask(UserConfigurationManager.TamerVisionConfig.EvoResultMask);
    }

    private void SaveConfiguration()
    {
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed;
        UserConfigurationManager.GeneralConfig.StartPage = StartPage;

        SaveMusicPlayerConfiguration();

        UserConfigurationManager.SetNarratorMode(IsNarratorModeSpeech ? NarratorMode.Speech : NarratorMode.Instant);

        UserConfigurationManager.SetAutoDetectGameVariant(GameVariantIsAutoDetected);

        if (GameVariantIsManual)
        {
            UserConfigurationManager.SetEvolutionCalculatorMode(_gameVariant);
        }

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorModeIsAuto ? EmulatorLinkSyncMode.Auto : EmulatorLinkSyncMode.Manual);
        UserConfigurationManager.SetEmulatorProcessName(SelectedEmulatorProcessName);

        UserConfigurationManager.SetTamerVisionShowEvo(TamerVisionShowEvo);
        UserConfigurationManager.SetTamerVisionEvoResultMask(
            TamerVisionEvoResultMaskIsBlurred ? EvoResultMask.Blurred :
            TamerVisionEvoResultMaskIsDigiGuess ? EvoResultMask.DigiGuess :
            TamerVisionEvoResultMaskIsAnonymous ? EvoResultMask.Anonymous :
            EvoResultMask.None);

        UserConfigurationManager.ChangeDigiRadarConfig(_ =>
        {
            foreach (IConfigurationOption option in DigiRadarOptions)
            {
                option.Apply();
            }
        });

        UserConfigurationManager.SaveConfiguration();

        _window.Close();
    }

    // The player has buttons of its own, so it only gets the settings that changed.
    private void SaveMusicPlayerConfiguration()
    {
        MusicPlayerConfig config = UserConfigurationManager.MusicPlayerConfig;
        MuteMode muteMode = MuteIsOn ? MuteMode.Mute : MuteMode.Unmuted;
        ShuffleMode shuffleMode = ShuffleModeIsOn ? ShuffleMode.Shuffle : ShuffleMode.Chronological;
        RepeatMode repeatMode = RepeatModeIsSingle ? RepeatMode.Single : RepeatMode.All;

        if (config.Volume != Volume || config.MuteMode != muteMode)
        {
            WPF.Services.MusicPlayer.SetVolume(Volume, muteMode);
        }

        if (config.ShuffleMode != shuffleMode)
        {
            WPF.Services.MusicPlayer.SetShuffleMode(shuffleMode);
        }

        if (config.RepeatMode != repeatMode)
        {
            WPF.Services.MusicPlayer.SetRepeatMode(repeatMode);
        }

        UserConfigurationManager.SetVolume(Volume);
        UserConfigurationManager.SetMuteIsOn(muteMode);
        UserConfigurationManager.SetShuffleModeIsOn(shuffleMode);
        UserConfigurationManager.SetRepeatModeIsSingle(repeatMode);
        UserConfigurationManager.SetOnCloseAction(PauseOnCloseWindow ? MusicPlayerOnCloseAction.Pause : MusicPlayerOnCloseAction.Nothing);
    }

    private void OpenEmulatorSelector()
    {
        EmulatorProcessPickerDialog dialog = new()
        {
            Owner = _window
        };

        EmulatorProcessPickerViewModel vm = new(dialog);

        dialog.DataContext = vm;

        if (dialog.ShowDialog() == true && vm.SelectedProcess != null)
        {
            SelectedEmulatorProcessName = vm.SelectedProcess.Name;
        }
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