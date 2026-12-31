using System.Reactive.Linq;
using System.Text.Json;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Shared.Tests.Services;

/// <summary>
/// What a player gets who starts the app for the first time, or updates from a version that did not have a setting yet.
/// </summary>
[TestFixture]
public sealed class UserConfigurationDefaultsTests
{
    private static IEnumerable<TestCaseData> Configurations()
    {
        yield return new TestCaseData(new UserConfiguration()).SetArgDisplayNames("New user");
        yield return new TestCaseData(JsonSerializer.Deserialize<UserConfiguration>("{}")!).SetArgDisplayNames("Empty file");
        yield return new TestCaseData(JsonSerializer.Deserialize<UserConfiguration>(
            """{ "GeneralConfig": {}, "SpeakingSimulatorConfig": {}, "MusicPlayerConfig": {}, "EvolutionCalculatorConfig": {}, "EmulatorLinkConfiguration": {}, "TamerVisionConfig": {}, "DigiRadarConfig": {} }""")!).SetArgDisplayNames("Empty parts");
    }

    [TestCaseSource(nameof(Configurations))]
    public void DigiRadar_ShouldShowEverything_ByDefault(UserConfiguration configuration)
    {
        // Act
        bool[] shown = typeof(DigiRadarConfig).GetProperties()
            .Where(property => property.Name.StartsWith("Show") && property.CanRead)
            .Select(property => (bool)property.GetValue(configuration.DigiRadarConfig)!)
            .ToArray();

        // Assert
        shown.Length.ShouldBe(14);
        shown.ShouldAllBe(isShown => isShown);
        configuration.DigiRadarConfig.SyncScreen.ShouldBeTrue();
        configuration.DigiRadarConfig.UsesDiscOfEmulator.ShouldBeFalse();
        configuration.DigiRadarConfig.DiscPath.ShouldBeNull();
    }

    [TestCaseSource(nameof(Configurations))]
    public void OtherSettings_ShouldHaveTheirNormalValue_ByDefault(UserConfiguration configuration)
    {
        // Assert
        configuration.GeneralConfig.SlideSpeed.ShouldBe(SlideSpeed.Medium);
        configuration.GeneralConfig.StartPage.ShouldBe(StartPage.EvolutionCalculator);
        configuration.SpeakingSimulatorConfig.NarratorMode.ShouldBe(NarratorMode.Speech);
        configuration.MusicPlayerConfig.Volume.ShouldBe(50);
        configuration.MusicPlayerConfig.MuteMode.ShouldBe(MuteMode.Unmuted);
        configuration.MusicPlayerConfig.RepeatMode.ShouldBe(RepeatMode.Single);
        configuration.MusicPlayerConfig.ShuffleMode.ShouldBe(ShuffleMode.Chronological);
        configuration.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Original);
        configuration.EvolutionCalculatorConfig.AutoDetectGameVariant.ShouldBeTrue();
        configuration.EmulatorLinkConfiguration.SelectedProcessName.ShouldBe("duckstation-qt-x64-ReleaseLTCG");
        configuration.EmulatorLinkConfiguration.EmulatorLinkSyncMode.ShouldBe(EmulatorLinkSyncMode.Auto);
        configuration.EmulatorLinkConfiguration.RetroArchIsSetUp.ShouldBeFalse();
        configuration.TamerVisionConfig.ShowEvo.ShouldBeFalse();
        configuration.TamerVisionConfig.EvoResultMask.ShouldBe(EvoResultMask.None);
    }

    private static IEnumerable<TestCaseData> MusicPlayerChanges()
    {
        yield return Create("Volume", () => UserConfigurationManager.SetVolume(33), config => config.Volume == 33);
        yield return Create("Mute", () => UserConfigurationManager.SetMuteIsOn(MuteMode.Mute), config => config.MuteMode == MuteMode.Mute);
        yield return Create("Shuffle", () => UserConfigurationManager.SetShuffleModeIsOn(ShuffleMode.Shuffle), config => config.ShuffleMode == ShuffleMode.Shuffle);
        yield return Create("Repeat", () => UserConfigurationManager.SetRepeatModeIsSingle(RepeatMode.All), config => config.RepeatMode == RepeatMode.All);
        yield return Create("On close", () => UserConfigurationManager.SetOnCloseAction(Enum.GetValues<MusicPlayerOnCloseAction>().Last()), config => config.OnCloseAction == Enum.GetValues<MusicPlayerOnCloseAction>().Last());

        static TestCaseData Create(string name, Action change, Func<MusicPlayerConfig, bool> hasChanged) => new TestCaseData(change, hasChanged).SetArgDisplayNames(name);
    }

    [TestCaseSource(nameof(MusicPlayerChanges))]
    public void MusicPlayerSetting_ShouldBeKeptAndTold_WhenItChanges(Action change, Func<MusicPlayerConfig, bool> hasChanged)
    {
        // Arrange
        MusicPlayerConfig config = UserConfigurationManager.MusicPlayerConfig;
        (int volume, MuteMode mute, ShuffleMode shuffle, RepeatMode repeat, MusicPlayerOnCloseAction onClose) = (config.Volume, config.MuteMode, config.ShuffleMode, config.RepeatMode, config.OnCloseAction);
        List<bool> received = [];
        using IDisposable subscription = UserConfigurationManager.CurrentMusicPlayerConfig.Subscribe(current => received.Add(hasChanged(current)));

        try
        {
            // Act
            change();

            // Assert
            received.Count.ShouldBe(2);
            received[^1].ShouldBeTrue();
        } finally
        {
            (config.Volume, config.MuteMode, config.ShuffleMode, config.RepeatMode, config.OnCloseAction) = (volume, mute, shuffle, repeat, onClose);
        }
    }

    [Test]
    public void ChangeDigiRadarConfig_ShouldTellAboutTheChange()
    {
        // Arrange
        bool original = UserConfigurationManager.DigiRadarConfig.ShowRoutes;
        List<bool> received = [];
        using IDisposable subscription = UserConfigurationManager.CurrentDigiRadarConfig.Subscribe(config => received.Add(config.ShowRoutes));

        try
        {
            // Act
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowRoutes = !original);

            // Assert
            received.ShouldBe([original, !original]);
        } finally
        {
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowRoutes = original);
        }
    }

    [Test]
    public void EmulatorLink_ShouldNotBeConnectedOrWaiting_WhenTheAppStarts()
    {
        // Arrange
        List<bool> received = [];

        // Act - nothing in this project ever signals a connection
        using IDisposable connected = EmulatorLinkEventHub.EmulatorConnectedObservable.Take(1).Subscribe(received.Add);
        using IDisposable waits = EmulatorLinkEventHub.EmulatorWaitsForSaveObservable.Take(1).Subscribe(received.Add);

        // Assert
        received.ShouldBe([false, false]);
    }
}