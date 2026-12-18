using DigimonWorld.Frontend.WPF.Constants;
using DigimonWorld.Frontend.WPF.Services;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Services;

[TestFixture]
public sealed class SpeakingSimulatorTests
{
    [TearDown]
    public void TearDown() => UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);

    [Test]
    public async Task SpeakAsync_ShouldShowWholeTextAtOnceWithoutKeyword_WhenModeIsInstant()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        using SpeakingSimulator sut = new();
        List<string> updates = [];
        int reveals = 0;

        // Act
        await sut.SpeakAsync($"Your Digimon becomes {JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord} Greymon!", updates.Add, showEvolutionAction: () => reveals++);

        // Assert
        updates.Count.ShouldBe(1);
        updates[0].ShouldNotContain(JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord);
        reveals.ShouldBe(1);
    }

    [Test]
    public async Task SpeakAsync_ShouldTypeWordByWord_WhenModeIsSpeech()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        List<string> updates = [];

        // Act
        await sut.SpeakAsync("one two three", updates.Add);

        // Assert
        updates.ShouldBe(["one ", "one two ", "one two three ", "one two three"]);
    }

    [Test]
    public async Task SpeakAsync_ShouldStopOldText_WhenNewTextStarts()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        string text = string.Empty;

        // Act
        Task first = sut.SpeakAsync("old old old old old old", update => text = update);
        await sut.SpeakAsync("new", update => text = update);
        await first;

        // Assert
        text.ShouldBe("new");
    }
}