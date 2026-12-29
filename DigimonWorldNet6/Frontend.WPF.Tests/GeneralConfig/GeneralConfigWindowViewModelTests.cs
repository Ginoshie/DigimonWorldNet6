using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;
using Player = DigimonWorld.Frontend.WPF.Services.MusicPlayer;

namespace Frontend.WPF.Tests.GeneralConfig;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class GeneralConfigWindowViewModelTests
{
    private GeneralConfigWindowViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        ResetConfiguration();
        _sut = new GeneralConfigWindowViewModel(new Window());
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        ResetConfiguration();
        File.Delete(UserConfigurationManager.ConfigFilePath);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void SectionCommands_ShouldSelectExactlyOneSection_WhenExecuted()
    {
        // Arrange
        (ICommand Command, Func<bool> IsSelected)[] sections =
        [
            (_sut.ShowGeneralConfigurationSectionCommand, () => _sut.GeneralConfigurationSectionIsSelected),
            (_sut.ShowMusicPlayerConfigurationSectionCommand, () => _sut.MusicPlayerConfigurationSectionIsSelected),
            (_sut.ShowNarrationConfigurationSectionCommand, () => _sut.NarrationConfigurationSectionIsSelected),
            (_sut.ShowEvolutionConfigurationSectionCommand, () => _sut.EvolutionConfigurationSectionIsSelected),
            (_sut.ShowEmulatorLinkConfigurationSectionCommand, () => _sut.EmulatorLinkConfigurationSectionIsSelected),
            (_sut.ShowTamerVisionConfigurationSectionCommand, () => _sut.TamerVisionConfigurationSectionIsSelected),
            (_sut.ShowDigiRadarConfigurationSectionCommand, () => _sut.DigiRadarConfigurationSectionIsSelected),
            (_sut.ShowDigiMapConfigurationSectionCommand, () => _sut.DigiMapConfigurationSectionIsSelected),
            (_sut.ShowHomeConfigurationSectionCommand, () => _sut.HomeConfigurationSectionIsSelected)
        ];

        _sut.HomeConfigurationSectionIsSelected.ShouldBeTrue();

        foreach ((ICommand command, Func<bool> isSelected) in sections)
        {
            // Act
            command.Execute(null);

            // Assert
            isSelected().ShouldBeTrue();
            sections.Count(section => section.IsSelected()).ShouldBe(1);
        }
    }

    [Test]
    public void EveryButton_ShouldFitInTheWindow_OnEverySection()
    {
        // Arrange: a window with the same size rules, because the real one looks for the main window.
        GeneralConfigWindow original = new();
        FrameworkElement root = (FrameworkElement)original.Content;
        original.Content = null;
        Window window = new() { Content = root, DataContext = _sut, SizeToContent = original.SizeToContent, WindowStyle = WindowStyle.None, AllowsTransparency = true, Opacity = 0, ShowInTaskbar = false, ShowActivated = false };
        window.Show();
        ICommand[] sections =
        [
            _sut.ShowHomeConfigurationSectionCommand, _sut.ShowGeneralConfigurationSectionCommand, _sut.ShowMusicPlayerConfigurationSectionCommand, _sut.ShowNarrationConfigurationSectionCommand, _sut.ShowEvolutionConfigurationSectionCommand,
            _sut.ShowEmulatorLinkConfigurationSectionCommand, _sut.ShowTamerVisionConfigurationSectionCommand, _sut.ShowDigiRadarConfigurationSectionCommand, _sut.ShowDigiMapConfigurationSectionCommand
        ];

        foreach (ICommand section in sections)
        {
            // Act
            section.Execute(null);
            window.UpdateLayout();
            UiThread.ProcessQueue();

            // Assert: the bottom right corner is there to click on.
            List<Button> buttons = FindButtons(root).Where(button => button.ActualHeight > 0).ToList();
            buttons.Count.ShouldBeGreaterThanOrEqualTo(9);
            buttons.Where(button => !IsHit(button, new Point(button.ActualWidth - 1, button.ActualHeight - 1))).Select(button => button.Content).ShouldBeEmpty();
        }

        window.Close();

        bool IsHit(Button button, Point corner) => VisualTreeHelper.HitTest(root, button.TranslatePoint(corner, root))?.VisualHit is { } hit && button.IsAncestorOf(hit);

        static IEnumerable<Button> FindButtons(DependencyObject parent) => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
            .Select(index => VisualTreeHelper.GetChild(parent, index))
            .SelectMany(child => child is Button button ? [button] : FindButtons(child));
    }

    [Test]
    public void Constructor_ShouldShowCurrentSettings_WhenTheyDifferFromDefaults()
    {
        // Arrange
        UserConfigurationManager.SetVolume(12);
        UserConfigurationManager.SetMuteIsOn(MuteMode.Mute);
        UserConfigurationManager.SetShuffleModeIsOn(ShuffleMode.Shuffle);
        UserConfigurationManager.SetRepeatModeIsSingle(RepeatMode.Single);
        UserConfigurationManager.SetOnCloseAction(MusicPlayerOnCloseAction.Pause);
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        UserConfigurationManager.SetTamerVisionShowEvo(true);
        UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.Blurred);

        // Act
        using GeneralConfigWindowViewModel sut = new(new Window());

        // Assert
        sut.Volume.ShouldBe(12);
        sut.MuteIsOn.ShouldBeTrue();
        sut.ShuffleModeIsOn.ShouldBeTrue();
        sut.RepeatModeIsSingle.ShouldBeTrue();
        sut.PauseOnCloseWindow.ShouldBeTrue();
        sut.IsNarratorModeInstant.ShouldBeTrue();
        sut.IsNarratorModeSpeech.ShouldBeFalse();
        sut.EmulatorModeIsManual.ShouldBeTrue();
        sut.TamerVisionShowEvo.ShouldBeTrue();
        sut.TamerVisionEvoResultMaskIsBlurred.ShouldBeTrue();
    }

    [Test]
    public void EvoResultMask_ShouldSelectExactlyOneOption_WhenChanged()
    {
        // Arrange
        (ICommand Command, EvoResultMask Mask)[] options =
        [
            (_sut.SetTamerVisionEvoResultMaskBlurredCommand, EvoResultMask.Blurred),
            (_sut.SetTamerVisionEvoResultMaskDigiGuessCommand, EvoResultMask.DigiGuess),
            (_sut.SetTamerVisionEvoResultMaskAnonymousCommand, EvoResultMask.Anonymous),
            (_sut.SetTamerVisionEvoResultMaskNoneCommand, EvoResultMask.None)
        ];

        foreach ((ICommand command, EvoResultMask mask) in options)
        {
            // Act
            command.Execute(null);

            // Assert
            _sut.SaveCommand.Execute(null);
            UserConfigurationManager.TamerVisionConfig.EvoResultMask.ShouldBe(mask);
            new[] { _sut.TamerVisionEvoResultMaskIsNone, _sut.TamerVisionEvoResultMaskIsBlurred, _sut.TamerVisionEvoResultMaskIsDigiGuess, _sut.TamerVisionEvoResultMaskIsAnonymous }
                .Count(isSelected => isSelected).ShouldBe(1);
        }
    }

    [Test]
    public void SlideSpeed_ShouldSelectExactlyOneOption_WhenChanged()
    {
        // Arrange
        (ICommand Command, SlideSpeed Speed)[] options =
        [
            (_sut.SetSlideSpeedSlowCommand, SlideSpeed.Slow),
            (_sut.SetSlideSpeedFastCommand, SlideSpeed.Fast),
            (_sut.SetSlideSpeedInstantCommand, SlideSpeed.Instant),
            (_sut.SetSlideSpeedMediumCommand, SlideSpeed.Medium)
        ];

        foreach ((ICommand command, SlideSpeed speed) in options)
        {
            // Act
            command.Execute(null);

            // Assert
            _sut.SaveCommand.Execute(null);
            UserConfigurationManager.GeneralConfig.SlideSpeed.ShouldBe(speed);
            new[] { _sut.SlideSpeedIsSlow, _sut.SlideSpeedIsMedium, _sut.SlideSpeedIsFast, _sut.SlideSpeedIsInstant }.Count(isSelected => isSelected).ShouldBe(1);
        }
    }

    [Test]
    public void ScreenOptions_ShouldEachChangeTheirOwnSetting_WhenHidden()
    {
        // Arrange: the Digi-Radar and the Digi-Map have the same names, but never change each other.
        DigiRadarConfig radar = UserConfigurationManager.DigiRadarConfig;
        DigiMapConfig map = UserConfigurationManager.DigiMapConfig;
        (string Name, Func<bool> IsShown)[] radarSettings = [.. GetSettings(radar), ("Charge areas:", () => radar.ShowChargeAreas)];
        (string Name, Func<bool> IsShown)[] mapSettings = [.. GetSettings(map), ("Missing residents:", () => map.ShowUnrecruitedResidents), ("Walking routes:", () => map.ShowRoutes), ("Sync screen:", () => map.SyncScreen)];
        (string Name, Func<bool> IsShown)[] settings = [.. radarSettings, .. mapSettings];

        _sut.DigiRadarOptions.OfType<ShowHideOption>().Select(option => option.Name).ShouldBe(radarSettings.Select(setting => setting.Name));
        _sut.DigiMapOptions.OfType<ShowHideOption>().Select(option => option.Name).ShouldBe(mapSettings.Select(setting => setting.Name));

        // The sync is the only one that is off by default.
        ((ShowHideOption)_sut.DigiMapOptions[^1]).ShowCommand.Execute(null);
        _sut.SaveCommand.Execute(null);

        foreach ((ShowHideOption option, (string _, Func<bool> isShown)) in _sut.DigiRadarOptions.Concat(_sut.DigiMapOptions).OfType<ShowHideOption>().Zip(settings))
        {
            // Act & Assert
            option.IsShown.ShouldBeTrue();
            option.HideCommand.Execute(null);
            option.IsHidden.ShouldBeTrue();
            isShown().ShouldBeTrue();
            _sut.SaveCommand.Execute(null);
            isShown().ShouldBeFalse();
            settings.Count(setting => !setting.IsShown()).ShouldBe(1);

            option.ShowCommand.Execute(null);
            option.IsShown.ShouldBeTrue();
            _sut.SaveCommand.Execute(null);
            isShown().ShouldBeTrue();
        }

        static (string Name, Func<bool> IsShown)[] GetSettings(ScreenConfig config) =>
        [
            ("Player:", () => config.ShowPlayer),
            ("Items:", () => config.ShowItems),
            ("Recruits:", () => config.ShowRecruits),
            ("Residents:", () => config.ShowResidents),
            ("Enemies:", () => config.ShowEnemies),
            ("Spawn chances:", () => config.ShowPercentages),
            ("Learnable moves:", () => config.ShowLearnableMoves),
            ("Unlearnable moves:", () => config.ShowUnlearnableMoves)
        ];
    }

    [Test]
    public void Labels_ShouldEachChangeTheirOwnSetting_WhenTheBoxIsCleared()
    {
        // Arrange
        ScreenConfig[] configs = [UserConfigurationManager.DigiRadarConfig, UserConfigurationManager.DigiMapConfig];
        TickBoxesOption[] options = [_sut.DigiRadarOptions.OfType<TickBoxesOption>().Single(), _sut.DigiMapOptions.OfType<TickBoxesOption>().Single()];
        bool[] all = GetAll();

        foreach ((TickBoxOption box, int index) in options.SelectMany(option => option.Boxes).Select((box, index) => (box, index)))
        {
            // Act
            box.IsTicked.ShouldBeTrue();
            box.IsTicked = false;
            GetAll().ShouldBe(all);
            _sut.SaveCommand.Execute(null);

            // Assert
            GetAll().ShouldBe(all.Select((_, other) => other != index));

            box.IsTicked = true;
            _sut.SaveCommand.Execute(null);
            GetAll().ShouldBe(all);
        }

        bool[] GetAll() => configs.SelectMany(config => new[] { config.ShowItemLabels, config.ShowRecruitLabels, config.ShowResidentLabels, config.ShowEnemyLabels }).ToArray();
    }

    [Test]
    public void Save_ShouldWriteEveryChosenSettingToFile_WhenExecuted()
    {
        // Arrange
        _sut.Volume = 21;
        _sut.SetSlideSpeedSlowCommand.Execute(null);
        _sut.SetMuteOnCommand.Execute(null);
        _sut.SetShuffleModeOnCommand.Execute(null);
        _sut.SetRepeatModeSingleCommand.Execute(null);
        _sut.SetPauseOnCloseCommand.Execute(null);
        _sut.SetNarratorModeInstantCommand.Execute(null);
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceCommand.Execute(null);
        _sut.SetEmulatorSyncModeManualCommand.Execute(null);
        _sut.SetTamerVisionShowEvoCommand.Execute(null);
        _sut.SetTamerVisionEvoResultMaskDigiGuessCommand.Execute(null);
        ((ShowHideOption)_sut.DigiRadarOptions[0]).HideCommand.Execute(null);
        ((ShowHideOption)_sut.DigiMapOptions[1]).HideCommand.Execute(null);

        // Act
        _sut.SaveCommand.Execute(null);

        // Assert
        UserConfiguration saved = UserConfigurationManager.GetConfiguration();
        saved.GeneralConfig.SlideSpeed.ShouldBe(SlideSpeed.Slow);
        saved.MusicPlayerConfig.Volume.ShouldBe(21);
        saved.MusicPlayerConfig.MuteMode.ShouldBe(MuteMode.Mute);
        saved.MusicPlayerConfig.ShuffleMode.ShouldBe(ShuffleMode.Shuffle);
        saved.MusicPlayerConfig.RepeatMode.ShouldBe(RepeatMode.Single);
        saved.MusicPlayerConfig.OnCloseAction.ShouldBe(MusicPlayerOnCloseAction.Pause);
        saved.SpeakingSimulatorConfig.NarratorMode.ShouldBe(NarratorMode.Instant);
        saved.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice);
        saved.EvolutionCalculatorConfig.AutoDetectGameVariant.ShouldBeFalse();
        saved.EmulatorLinkConfiguration.EmulatorLinkSyncMode.ShouldBe(EmulatorLinkSyncMode.Manual);
        saved.TamerVisionConfig.ShowEvo.ShouldBeTrue();
        saved.TamerVisionConfig.EvoResultMask.ShouldBe(EvoResultMask.DigiGuess);
        saved.DigiRadarConfig.ShowPlayer.ShouldBeFalse();
        saved.DigiRadarConfig.ShowItems.ShouldBeTrue();
        saved.DigiMapConfig.ShowItems.ShouldBeFalse();
        saved.DigiMapConfig.ShowRoutes.ShouldBeTrue();
    }

    [Test]
    public void Settings_ShouldOnlyChangeWhenSaved_WhenTheUserPicksOthers()
    {
        // Arrange
        string before = JsonSerializer.Serialize(UserConfigurationManager.GetConfiguration());
        List<object> changes = [];
        using CompositeDisposable subscriptions = new(
            UserConfigurationManager.CurrentMusicPlayerConfig.Skip(1).Subscribe(changes.Add),
            UserConfigurationManager.CurrentSpeakingSimulatorConfig.Skip(1).Subscribe(changes.Add),
            UserConfigurationManager.CurrentEvolutionCalculatorConfig.Skip(1).Subscribe(changes.Add),
            UserConfigurationManager.CurrentTamerVisionConfig.Skip(1).Subscribe(changes.Add),
            UserConfigurationManager.CurrentDigiRadarConfig.Skip(1).Subscribe(changes.Add),
            UserConfigurationManager.CurrentDigiMapConfig.Skip(1).Subscribe(changes.Add),
            EmulatorLinkEventHub.EmulatorLinkSyncModeChangedObservable.Subscribe(mode => changes.Add(mode)));

        // Act
        _sut.Volume = 20;
        _sut.SetSlideSpeedSlowCommand.Execute(null);
        _sut.SetMuteOnCommand.Execute(null);
        _sut.SetShuffleModeOnCommand.Execute(null);
        _sut.SetRepeatModeSingleCommand.Execute(null);
        _sut.SetPauseOnCloseCommand.Execute(null);
        _sut.SetNarratorModeInstantCommand.Execute(null);
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceMyotismonEnabledCommand.Execute(null);
        _sut.SetEmulatorSyncModeManualCommand.Execute(null);
        _sut.SetTamerVisionShowEvoCommand.Execute(null);
        _sut.SetTamerVisionEvoResultMaskBlurredCommand.Execute(null);
        ((ShowHideOption)_sut.DigiRadarOptions[0]).HideCommand.Execute(null);
        ((ShowHideOption)_sut.DigiMapOptions[1]).HideCommand.Execute(null);

        // Assert
        changes.ShouldBeEmpty();
        JsonSerializer.Serialize(UserConfigurationManager.GetConfiguration()).ShouldBe(before);
        Player.Volume.ShouldBe(0.5f);
        Player.ShuffleMode.ShouldBe(ShuffleMode.Chronological);
        Player.RepeatMode.ShouldBe(RepeatMode.All);
        using GeneralConfigWindowViewModel reopened = new(new Window());
        reopened.Volume.ShouldBe(50);
        reopened.SlideSpeedIsMedium.ShouldBeTrue();
        reopened.GameVariantIsAutoDetected.ShouldBeTrue();
    }

    [Test]
    public void Save_ShouldChangeThePlayerRightAway_WhenMusicSettingsChanged()
    {
        // Act & Assert
        _sut.Volume = 20;
        _sut.SetShuffleModeOnCommand.Execute(null);
        _sut.SetRepeatModeSingleCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        Player.Volume.ShouldBe(0.2f);
        Player.ShuffleMode.ShouldBe(ShuffleMode.Shuffle);
        Player.RepeatMode.ShouldBe(RepeatMode.Single);

        _sut.SetMuteOnCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        Player.Volume.ShouldBe(0);
        Player.UnMute();
        Player.Volume.ShouldBe(0.2f);

        // The user turned up the volume in the player, and saves something else.
        Player.Volume = 0.7f;
        _sut.SetTamerVisionShowEvoCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        Player.Volume.ShouldBe(0.7f);
    }

    [Test]
    public void Constructor_ShouldLeaveThePlayerAlone_WhenItDiffersFromTheSettings()
    {
        // Arrange
        Player.Volume = 0.7f;
        Player.SetShuffleMode(ShuffleMode.Shuffle);

        // Act
        using GeneralConfigWindowViewModel sut = new(new Window());

        // Assert
        Player.Volume.ShouldBe(0.7f);
        Player.ShuffleMode.ShouldBe(ShuffleMode.Shuffle);
    }

    [Test]
    public void Save_ShouldCloseTheWindow_WhenExecuted()
    {
        // Arrange
        Window window = new();
        bool isClosed = false;
        window.Closed += (_, _) => isClosed = true;
        using GeneralConfigWindowViewModel sut = new(window);

        // Act
        sut.SaveCommand.Execute(null);

        // Assert
        isClosed.ShouldBeTrue();
    }

    [Test]
    public void GameVersion_ShouldBeDetectedAutomatically_WhenNothingIsChosen()
    {
        // Assert
        _sut.GameVariantIsAutoDetected.ShouldBeTrue();
        _sut.GameVariantIsManual.ShouldBeFalse();
        _sut.ViceOptionsAreEnabled.ShouldBeFalse();
    }

    [Test]
    public void DetectionCommands_ShouldSwitchBetweenAutoAndManual_WhenExecuted()
    {
        // Act & Assert
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.GameVariantIsManual.ShouldBeTrue();
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.EvolutionCalculatorConfig.AutoDetectGameVariant.ShouldBeFalse();

        _sut.SetGameVariantDetectionAutoCommand.Execute(null);
        _sut.GameVariantIsAutoDetected.ShouldBeTrue();
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.EvolutionCalculatorConfig.AutoDetectGameVariant.ShouldBeTrue();
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    public void VariantCommands_ShouldChooseTheBaseGame_WhenExecuted(GameVariant variant)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(variant == GameVariant.Vice ? GameVariant.Original : GameVariant.Vice);
        _sut.SetGameVariantDetectionManualCommand.Execute(null);

        // Act
        (variant == GameVariant.Vice ? _sut.SetEvolutionCalculatorModeViceCommand : _sut.SetEvolutionCalculatorModeOriginalCommand).Execute(null);
        _sut.SaveCommand.Execute(null);

        // Assert
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(variant);
    }

    [Test]
    public void PatchCommands_ShouldToggleThePatches_WhenTheGameIsVice()
    {
        // Arrange
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceCommand.Execute(null);

        // Act & Assert
        _sut.SetEvolutionCalculatorModeViceMyotismonEnabledCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeVicePanjyamonEnabledCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch);

        _sut.SetEvolutionCalculatorModeViceMyotismonDisabledCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.PanjyamonPatch);

        _sut.SetEvolutionCalculatorModeOriginalCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Original);
    }

    [Test]
    public void PatchCommands_ShouldDoNothing_WhenTheGameIsNotVice()
    {
        // Act
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceMyotismonEnabledCommand.Execute(null);
        _sut.SaveCommand.Execute(null);

        // Assert
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Original);
    }

    [Test]
    public void ViceOptions_ShouldBeEnabled_OnlyWhenChosenByHandForVice()
    {
        // Act & Assert
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.ViceOptionsAreEnabled.ShouldBeFalse();
        _sut.SetEvolutionCalculatorModeViceCommand.Execute(null);
        _sut.ViceOptionsAreEnabled.ShouldBeTrue();

        // Auto shows the version of the last played game again.
        _sut.SetGameVariantDetectionAutoCommand.Execute(null);
        _sut.ViceOptionsAreEnabled.ShouldBeFalse();
        _sut.EvolutionCalculatorModeIsOriginal.ShouldBeTrue();
    }

    [Test]
    public void GameVersion_ShouldFollowTheDetectedVersion_WhenDetectedAutomatically()
    {
        // Act - what the emulator link does after recognizing the game
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice | GameVariant.PanjyamonPatch);

        // Assert
        UiThread.WaitUntil(() => _sut.VicePanjyamonEnabled, "the version is shown");
        _sut.EvolutionCalculatorModeIsOriginal.ShouldBeFalse();
        _sut.ViceMyotismonEnabled.ShouldBeFalse();
    }

    [Test]
    public void GameVersion_ShouldKeepTheChoice_WhenAGameIsDetectedWhileChoosingByHand()
    {
        // Arrange
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeOriginalCommand.Execute(null);
        bool isRaised = false;
        _sut.PropertyChanged += (_, _) => isRaised = true;

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.WaitUntil(() => isRaised, "the change is handled");

        // Assert
        _sut.EvolutionCalculatorModeIsOriginal.ShouldBeTrue();
        _sut.EvolutionCalculatorModeIsVice.ShouldBeFalse();
    }

    private static void ResetConfiguration()
    {
        UserConfigurationManager.GeneralConfig.SlideSpeed = SlideSpeed.Medium;
        Player.SetVolume(50, MuteMode.Unmuted);
        Player.SetShuffleMode(ShuffleMode.Chronological);
        Player.SetRepeatMode(RepeatMode.All);
        UserConfigurationManager.SetVolume(50);
        UserConfigurationManager.SetMuteIsOn(MuteMode.Unmuted);
        UserConfigurationManager.SetShuffleModeIsOn(ShuffleMode.Chronological);
        UserConfigurationManager.SetRepeatModeIsSingle(RepeatMode.All);
        UserConfigurationManager.SetOnCloseAction(MusicPlayerOnCloseAction.Nothing);
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetAutoDetectGameVariant(true);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UserConfigurationManager.SetTamerVisionShowEvo(false);
        UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.None);
        UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowPlayer = true);
        UserConfigurationManager.ChangeDigiMapConfig(config => config.ShowItems = true);
    }
}