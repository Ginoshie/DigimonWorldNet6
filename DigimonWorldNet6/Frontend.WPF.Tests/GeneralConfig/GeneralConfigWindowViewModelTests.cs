using System.Windows;
using System.Windows.Input;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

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
            (_sut.ShowMusicPlayerConfigurationSectionCommand, () => _sut.MusicPlayerConfigurationSectionIsSelected),
            (_sut.ShowNarrationConfigurationSectionCommand, () => _sut.NarrationConfigurationSectionIsSelected),
            (_sut.ShowEmulatorLinkConfigurationSectionCommand, () => _sut.EmulatorLinkConfigurationSectionIsSelected),
            (_sut.ShowTamerVisionConfigurationSectionCommand, () => _sut.TamerVisionConfigurationSectionIsSelected),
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
            UserConfigurationManager.TamerVisionConfig.EvoResultMask.ShouldBe(mask);
            new[] { _sut.TamerVisionEvoResultMaskIsNone, _sut.TamerVisionEvoResultMaskIsBlurred, _sut.TamerVisionEvoResultMaskIsDigiGuess, _sut.TamerVisionEvoResultMaskIsAnonymous }
                .Count(isSelected => isSelected).ShouldBe(1);
        }
    }

    [Test]
    public void Save_ShouldWriteEveryChosenSettingToFile_WhenExecuted()
    {
        // Arrange
        _sut.Volume = 21;
        _sut.SetMuteOnCommand.Execute(null);
        _sut.SetShuffleModeOnCommand.Execute(null);
        _sut.SetRepeatModeSingleCommand.Execute(null);
        _sut.SetPauseOnCloseCommand.Execute(null);
        _sut.SetNarratorModeInstantCommand.Execute(null);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        _sut.SetEmulatorSyncModeManualCommand.Execute(null);
        _sut.SetTamerVisionShowEvoCommand.Execute(null);
        _sut.SetTamerVisionEvoResultMaskDigiGuessCommand.Execute(null);

        // Act
        _sut.SaveCommand.Execute(null);

        // Assert
        UserConfiguration saved = UserConfigurationManager.GetConfiguration();
        saved.MusicPlayerConfig.Volume.ShouldBe(21);
        saved.MusicPlayerConfig.MuteMode.ShouldBe(MuteMode.Mute);
        saved.MusicPlayerConfig.ShuffleMode.ShouldBe(ShuffleMode.Shuffle);
        saved.MusicPlayerConfig.RepeatMode.ShouldBe(RepeatMode.Single);
        saved.MusicPlayerConfig.OnCloseAction.ShouldBe(MusicPlayerOnCloseAction.Pause);
        saved.SpeakingSimulatorConfig.NarratorMode.ShouldBe(NarratorMode.Instant);
        saved.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice);
        saved.EmulatorLinkConfiguration.EmulatorLinkSyncMode.ShouldBe(EmulatorLinkSyncMode.Manual);
        saved.TamerVisionConfig.ShowEvo.ShouldBeTrue();
        saved.TamerVisionConfig.EvoResultMask.ShouldBe(EvoResultMask.DigiGuess);
    }

    [Test]
    public void SelectedEmulatorProcessName_ShouldFollowProcessPicker_WhenNameChanges()
    {
        // Act
        EmulatorLinkEventHub.SignalEmulatorProcessNameChanged("other-emulator");

        // Assert
        _sut.SelectedEmulatorProcessName.ShouldBe("other-emulator");
    }

    private static void ResetConfiguration()
    {
        UserConfigurationManager.SetVolume(50);
        UserConfigurationManager.SetMuteIsOn(MuteMode.Unmuted);
        UserConfigurationManager.SetShuffleModeIsOn(ShuffleMode.Chronological);
        UserConfigurationManager.SetRepeatModeIsSingle(RepeatMode.All);
        UserConfigurationManager.SetOnCloseAction(MusicPlayerOnCloseAction.Nothing);
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UserConfigurationManager.SetTamerVisionShowEvo(false);
        UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.None);
    }
}