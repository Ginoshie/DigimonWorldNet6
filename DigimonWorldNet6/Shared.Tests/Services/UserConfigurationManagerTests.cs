using System.Text.Json;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Shared.Tests.Services;

[TestFixture]
public sealed class UserConfigurationManagerTests
{
    [Test]
    public void ConfigPath_ShouldBeInRoamingAppData_SoUpdatesDoNotRemoveIt()
    {
        // Act
        string path = UserConfigurationManager.ConfigFilePath;

        // Assert
        path.ShouldBe(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DW1Tool", "userconfig.json"));
    }

    [Test]
    public void UserConfiguration_ShouldKeepEverySetting_WhenSavedAndLoaded()
    {
        // Arrange
        UserConfiguration configuration = new();
        configuration.MusicPlayerConfig.Volume = 12;
        configuration.MusicPlayerConfig.MuteMode = MuteMode.Mute;
        configuration.MusicPlayerConfig.ShuffleMode = ShuffleMode.Shuffle;
        configuration.MusicPlayerConfig.RepeatMode = RepeatMode.All;
        configuration.SpeakingSimulatorConfig.NarratorMode = NarratorMode.Instant;
        configuration.EvolutionCalculatorConfig.GameVariant = GameVariant.Vice | GameVariant.PanjyamonPatch;
        configuration.EmulatorLinkConfiguration.SelectedProcessName = "my-duckstation";
        configuration.TamerVisionConfig.ShowEvo = true;
        string expected = JsonSerializer.Serialize(configuration);

        // Act
        UserConfiguration loaded = JsonSerializer.Deserialize<UserConfiguration>(expected)!;

        // Assert
        JsonSerializer.Serialize(loaded).ShouldBe(expected);
        loaded.MusicPlayerConfig.Volume.ShouldBe(12);
        loaded.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.PanjyamonPatch);
        loaded.EmulatorLinkConfiguration.SelectedProcessName.ShouldBe("my-duckstation");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DigiRadarConfig_ShouldKeepTheChoiceForNames_WhenTheFileIsOfVersion180(bool areShown)
    {
        // Act
        DigiRadarConfig config = JsonSerializer.Deserialize<DigiRadarConfig>($$"""{ "ShowItems": true, "ShowNames": {{(areShown ? "true" : "false")}} }""")!;

        // Assert
        new[] { config.ShowItemLabels, config.ShowRecruitLabels, config.ShowResidentLabels, config.ShowEnemyLabels }.ShouldAllBe(isShown => isShown == areShown);
        JsonSerializer.Serialize(config).ShouldNotContain("ShowNames");
        // That version always showed the screen of the player.
        config.SyncScreen.ShouldBeTrue();
    }

    [Test]
    public void SaveConfiguration_ShouldCreateFileThatLoadsBack_WhenFolderDoesNotExist()
    {
        // Arrange
        string originalPath = UserConfigurationManager.ConfigFilePath;
        int originalVolume = UserConfigurationManager.MusicPlayerConfig.Volume;
        string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        UserConfigurationManager.ConfigFilePath = Path.Combine(directory, "userconfig.json");

        try
        {
            UserConfigurationManager.SetVolume(37);

            // Act
            UserConfigurationManager.SaveConfiguration();

            // Assert
            UserConfigurationManager.GetConfiguration().MusicPlayerConfig.Volume.ShouldBe(37);
        } finally
        {
            UserConfigurationManager.ConfigFilePath = originalPath;
            UserConfigurationManager.SetVolume(originalVolume);
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestCase("")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("{\"MusicPlayerConfig\":{\"Volume\":\"loud\"}}")]
    public void GetConfiguration_ShouldReturnDefaults_WhenFileIsDamaged(string content)
    {
        // Arrange
        string originalPath = UserConfigurationManager.ConfigFilePath;
        UserConfigurationManager.ConfigFilePath = Path.GetTempFileName();

        try
        {
            File.WriteAllText(UserConfigurationManager.ConfigFilePath, content);

            // Act
            UserConfiguration result = UserConfigurationManager.GetConfiguration();

            // Assert
            JsonSerializer.Serialize(result).ShouldBe(JsonSerializer.Serialize(new UserConfiguration()));
        } finally
        {
            File.Delete(UserConfigurationManager.ConfigFilePath);
            UserConfigurationManager.ConfigFilePath = originalPath;
        }
    }

    [Test]
    public void GetConfiguration_ShouldReturnDefaults_WhenThereIsNoFile()
    {
        // Arrange
        string originalPath = UserConfigurationManager.ConfigFilePath;
        UserConfigurationManager.ConfigFilePath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        try
        {
            // Act
            UserConfiguration result = UserConfigurationManager.GetConfiguration();

            // Assert
            JsonSerializer.Serialize(result).ShouldBe(JsonSerializer.Serialize(new UserConfiguration()));
        } finally
        {
            UserConfigurationManager.ConfigFilePath = originalPath;
        }
    }

    [Test]
    public void SaveConfiguration_ShouldNotThrow_WhenTheFileCannotBeWritten()
    {
        // Arrange - a folder has the name of the file
        string originalPath = UserConfigurationManager.ConfigFilePath;
        string directory = Directory.CreateTempSubdirectory().FullName;
        UserConfigurationManager.ConfigFilePath = directory;

        try
        {
            // Act
            Action act = UserConfigurationManager.SaveConfiguration;

            // Assert
            act.ShouldNotThrow();
        } finally
        {
            UserConfigurationManager.ConfigFilePath = originalPath;
            Directory.Delete(directory);
        }
    }

    [Test]
    public void SetEmulatorProcessName_ShouldOnlySignal_WhenTheNameChanges()
    {
        // Arrange
        string originalName = UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName;
        List<string> signals = [];
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorProcessNameChangedObservable.Subscribe(signals.Add);

        try
        {
            // Act
            UserConfigurationManager.SetEmulatorProcessName("my-duckstation");
            UserConfigurationManager.SetEmulatorProcessName("my-duckstation");

            // Assert
            signals.ShouldBe(["my-duckstation"]);
            UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName.ShouldBe("my-duckstation");
        } finally
        {
            UserConfigurationManager.SetEmulatorProcessName(originalName);
        }
    }
}