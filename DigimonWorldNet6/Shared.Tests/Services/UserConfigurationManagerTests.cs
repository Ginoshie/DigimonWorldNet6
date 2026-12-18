using System.Text.Json;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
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
}