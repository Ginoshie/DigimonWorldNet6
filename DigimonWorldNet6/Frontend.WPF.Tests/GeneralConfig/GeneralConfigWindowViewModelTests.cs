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
            _sut.ShowEmulatorLinkConfigurationSectionCommand, _sut.ShowTamerVisionConfigurationSectionCommand, _sut.ShowDigiRadarConfigurationSectionCommand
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
    public void StartPage_ShouldSelectExactlyOneOption_WhenChanged()
    {
        // Arrange
        (ICommand Command, StartPage Page)[] options =
        [
            (_sut.SetStartPageDigiWikiCommand, StartPage.DigiWiki),
            (_sut.SetStartPageTamerVisionCommand, StartPage.TamerVision),
            (_sut.SetStartPageEvoTreeCommand, StartPage.EvoTree),
            (_sut.SetStartPageDigiRadarCommand, StartPage.DigiRadar),
            (_sut.SetStartPageCheatSheetCommand, StartPage.CheatSheet),
            (_sut.SetStartPageTrainingCommand, StartPage.Training),
            (_sut.SetStartPageEvolutionCalculatorCommand, StartPage.EvolutionCalculator)
        ];

        foreach ((ICommand command, StartPage page) in options)
        {
            // Act
            command.Execute(null);

            // Assert
            _sut.SaveCommand.Execute(null);
            UserConfigurationManager.GetConfiguration().GeneralConfig.StartPage.ShouldBe(page);
            new[] { _sut.StartPageIsEvolutionCalculator, _sut.StartPageIsDigiWiki, _sut.StartPageIsTamerVision, _sut.StartPageIsEvoTree, _sut.StartPageIsDigiRadar, _sut.StartPageIsCheatSheet, _sut.StartPageIsTraining }.Count(isSelected => isSelected).ShouldBe(1);
        }
    }

    [Test]
    public void ScreenOptions_ShouldEachChangeTheirOwnSetting_WhenHidden()
    {
        // Arrange
        DigiRadarConfig config = UserConfigurationManager.DigiRadarConfig;
        (string Name, Func<bool> IsShown)[] settings =
        [
            ("Player:", () => config.ShowPlayer),
            ("Items:", () => config.ShowItems),
            ("Recruits:", () => config.ShowRecruits),
            ("Residents:", () => config.ShowResidents),
            ("Missing residents:", () => config.ShowUnrecruitedResidents),
            ("Enemies:", () => config.ShowEnemies),
            ("Spawn chances:", () => config.ShowPercentages),
            ("Learnable moves:", () => config.ShowLearnableMoves),
            ("Unlearnable moves:", () => config.ShowUnlearnableMoves),
            ("Walking routes:", () => config.ShowRoutes),
            ("Sync screen:", () => config.SyncScreen)
        ];

        _sut.DigiRadarOptions.OfType<ShowHideOption>().Select(option => option.Name).ShouldBe(settings.Select(setting => setting.Name));

        ((ShowHideOption)_sut.DigiRadarOptions[0]).ShowText.ShouldBe("Show");
        ((ShowHideOption)_sut.DigiRadarOptions[0]).HideText.ShouldBe("Hide");
        ((ShowHideOption)_sut.DigiRadarOptions[^1]).ShowText.ShouldBe("ON");
        ((ShowHideOption)_sut.DigiRadarOptions[^1]).HideText.ShouldBe("OFF");

        // The tests start without the sync.
        ((ShowHideOption)_sut.DigiRadarOptions[^1]).ShowCommand.Execute(null);
        _sut.SaveCommand.Execute(null);

        foreach ((ShowHideOption option, (string _, Func<bool> isShown)) in _sut.DigiRadarOptions.OfType<ShowHideOption>().Zip(settings))
        {
            // Act & Assert
            option.IsShown.ShouldBeTrue();
            option.ShouldTellEveryChange(() => option.HideCommand.Execute(null));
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
    }

    [Test]
    public void Labels_ShouldEachChangeTheirOwnSetting_WhenTheBoxIsCleared()
    {
        // Arrange
        DigiRadarConfig config = UserConfigurationManager.DigiRadarConfig;
        TickBoxesOption option = _sut.DigiRadarOptions.OfType<TickBoxesOption>().Single();
        bool[] all = GetAll();
        option.Name.ShouldBe("Labels on map:");
        option.Boxes.Select(box => box.Name).ShouldBe(["Items", "Recruits", "Residents", "Enemies"]);

        foreach ((TickBoxOption box, int index) in option.Boxes.Select((box, index) => (box, index)))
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

        bool[] GetAll() => [config.ShowItemLabels, config.ShowRecruitLabels, config.ShowResidentLabels, config.ShowEnemyLabels];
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
        ((ShowHideOption)_sut.DigiRadarOptions[1]).HideCommand.Execute(null);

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
        saved.DigiRadarConfig.ShowItems.ShouldBeFalse();
        saved.DigiRadarConfig.ShowRoutes.ShouldBeTrue();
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
        ((ShowHideOption)_sut.DigiRadarOptions[1]).HideCommand.Execute(null);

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
        UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowPlayer = config.ShowItems = true);
    }

    [Test]
    public void EveryChoice_ShouldBeShownRightAway_WhenTheUserClicksThroughTheWindow()
    {
        // Arrange: everything that changes a choice in this window, but not what saves, closes, connects or opens another window.
        string[] others = [nameof(_sut.SaveCommand), nameof(_sut.CloseCommand), nameof(_sut.OpenEmulatorSelectorCommand), nameof(_sut.ReconnectEmulatorCommand)];
        List<(string Name, ICommand Command)> commands = typeof(GeneralConfigWindowViewModel).GetProperties()
            .Where(property => property.PropertyType == typeof(ICommand) && !others.Contains(property.Name))
            .Select(property => (property.Name, (ICommand)property.GetValue(_sut)!))
            .ToList();
        commands.Count.ShouldBeGreaterThan(40);

        // Act & Assert: the second and third time every choice was another one before, also in the other direction.
        foreach ((string name, ICommand command) in commands.Concat(commands).Concat(commands.AsEnumerable().Reverse()).Concat(commands))
        {
            _sut.ShouldTellEveryChange(() => command.Execute(null), name);

            _sut.MuteIsOff.ShouldBe(!_sut.MuteIsOn);
            _sut.ShuffleModeIsOff.ShouldBe(!_sut.ShuffleModeIsOn);
            _sut.RepeatModeIsAll.ShouldBe(!_sut.RepeatModeIsSingle);
            _sut.DoNothingOnCloseWindow.ShouldBe(!_sut.PauseOnCloseWindow);
            _sut.TamerVisionHideEvo.ShouldBe(!_sut.TamerVisionShowEvo);
            _sut.EmulatorModeIsManual.ShouldBe(!_sut.EmulatorModeIsAuto);
            _sut.GameVariantIsManual.ShouldBe(!_sut.GameVariantIsAutoDetected);
            _sut.ViceMyotismonDisabled.ShouldBe(!_sut.ViceMyotismonEnabled);
            _sut.VicePanjyamonDisabled.ShouldBe(!_sut.VicePanjyamonEnabled);
        }
    }

    [Test]
    public void OnAndOffCommands_ShouldBothBeSaved_WhenTheUserChangesTheirMind()
    {
        // Arrange
        (ICommand On, ICommand Off, Func<bool> IsOn, Func<UserConfiguration, bool> IsSaved)[] settings =
        [
            (_sut.SetMuteOnCommand, _sut.SetMuteOffCommand, () => _sut.MuteIsOn, saved => saved.MusicPlayerConfig.MuteMode == MuteMode.Mute),
            (_sut.SetShuffleModeOnCommand, _sut.SetShuffleModeOffCommand, () => _sut.ShuffleModeIsOn, saved => saved.MusicPlayerConfig.ShuffleMode == ShuffleMode.Shuffle),
            (_sut.SetRepeatModeSingleCommand, _sut.SetRepeatModeAllCommand, () => _sut.RepeatModeIsSingle, saved => saved.MusicPlayerConfig.RepeatMode == RepeatMode.Single),
            (_sut.SetPauseOnCloseCommand, _sut.SetDoNothingOnCloseCommand, () => _sut.PauseOnCloseWindow, saved => saved.MusicPlayerConfig.OnCloseAction == MusicPlayerOnCloseAction.Pause),
            (_sut.SetNarratorModeSpeechCommand, _sut.SetNarratorModeInstantCommand, () => _sut.IsNarratorModeSpeech, saved => saved.SpeakingSimulatorConfig.NarratorMode == NarratorMode.Speech),
            (_sut.SetEmulatorSyncModeAutoCommand, _sut.SetEmulatorSyncModeManualCommand, () => _sut.EmulatorModeIsAuto, saved => saved.EmulatorLinkConfiguration.EmulatorLinkSyncMode == EmulatorLinkSyncMode.Auto),
            (_sut.SetTamerVisionShowEvoCommand, _sut.SetTamerVisionHideEvoCommand, () => _sut.TamerVisionShowEvo, saved => saved.TamerVisionConfig.ShowEvo)
        ];

        foreach ((ICommand on, ICommand off, Func<bool> isOn, Func<UserConfiguration, bool> isSaved) in settings)
        {
            foreach (bool expected in new[] { true, false, true })
            {
                // Act
                (expected ? on : off).Execute(null);
                _sut.SaveCommand.Execute(null);

                // Assert
                isOn().ShouldBe(expected);
                isSaved(UserConfigurationManager.GetConfiguration()).ShouldBe(expected);
            }
        }
    }

    [Test]
    public void PanjyamonPatch_ShouldBeSaved_WhenItIsTurnedOnAndOff()
    {
        // Arrange
        _sut.SetGameVariantDetectionManualCommand.Execute(null);
        _sut.SetEvolutionCalculatorModeViceCommand.Execute(null);
        _sut.VicePanjyamonEnabled.ShouldBeFalse();

        // Act & Assert
        _sut.SetEvolutionCalculatorModeVicePanjyamonEnabledCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.GetConfiguration().EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.PanjyamonPatch);

        _sut.SetEvolutionCalculatorModeVicePanjyamonDisabledCommand.Execute(null);
        _sut.SaveCommand.Execute(null);
        UserConfigurationManager.GetConfiguration().EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice);
    }
}