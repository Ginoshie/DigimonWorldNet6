using System.Diagnostics;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Enums;
using DigimonWorld.Frontend.Common.Services;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.Common.Tests.Services;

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

    [Test]
    public async Task SpeakAsync_ShouldRevealTheEvolutionAtTheKeyword_WhenModeIsSpeech()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        string text = string.Empty;
        List<string> textAtReveal = [];

        // Act
        await sut.SpeakAsync($"It becomes {JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord} Greymon", update => text = update, showEvolutionAction: () => textAtReveal.Add(text));

        // Assert
        textAtReveal.ShouldBe(["It becomes "]);
        text.ShouldBe("It becomes  Greymon");
    }

    [Test]
    public async Task RequestInstantDisplay_ShouldShowTheWholeTextAndTheEvolution_WhileSpeaking()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        List<string> updates = [];
        int reveals = 0;

        // Act
        Task speaking = sut.SpeakAsync($"one two three {JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord} four", updates.Add, showEvolutionAction: () => reveals++);
        sut.RequestInstantDisplay();
        await speaking;

        // Assert
        updates.ShouldBe(["one ", "one two three  four"]);
        reveals.ShouldBe(1);
    }

    [TestCase(SpeechDelay.Short)]
    [TestCase(SpeechDelay.Long)]
    public async Task SpeakAsync_ShouldWaitBeforeSpeaking_WhenThereIsADelay(SpeechDelay delay)
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        List<string> updates = [];

        // Act
        Task speaking = sut.SpeakAsync("one", updates.Add, delay);
        int updatesBeforeDelay = updates.Count;
        sut.RequestInstantDisplay();
        await speaking;

        // Assert
        updatesBeforeDelay.ShouldBe(0);
        updates.ShouldBe(["one"]);
    }

    [Test]
    public async Task SpeakAsync_ShouldNotWait_WhenModeIsInstant()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        using SpeakingSimulator sut = new();
        List<string> updates = [];

        // Act
        Task speaking = sut.SpeakAsync("one two", updates.Add, SpeechDelay.Long);

        // Assert
        updates.ShouldBe(["one two"]);
        await speaking;
    }

    [TestCase(NarratorMode.Speech, "one ")]
    [TestCase(NarratorMode.Instant, "one two")]
    public async Task SpeakAgain_ShouldStartOverWithTheLastText(NarratorMode mode, string expected)
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(mode);
        using SpeakingSimulator sut = new();
        List<string> updates = [];
        await sut.SpeakAsync("old", updates.Add);
        await sut.SpeakAsync("one two", updates.Add);
        updates.Clear();

        // Act
        sut.SpeakAgain();

        // Assert
        updates.ShouldBe([string.Empty, expected]);
    }

    // Every word takes 150 milliseconds. The narrator waits longer after three dots, and before the evolution appears.
    [TestCase(". . .", 1100)]
    [TestCase("becomes KEYWORD Greymon", 800)]
    public async Task SpeakAsync_ShouldPause_WhenSomethingIsAboutToHappen(string text, int minimum)
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        Stopwatch stopwatch = Stopwatch.StartNew();

        // Act
        await sut.SpeakAsync(text.Replace("KEYWORD", JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord), _ => { });

        // Assert: the clocks can differ a bit.
        stopwatch.ElapsedMilliseconds.ShouldBeGreaterThan(minimum - 50);
    }

    [Test]
    public async Task SpeakAsync_ShouldShowTheEvolutionAtOnce_WhenTheTextDoesNotTellWhen()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        List<string> steps = [];

        // Act
        await sut.SpeakAsync("one two", steps.Add, showEvolutionAction: () => steps.Add("evolution"));

        // Assert
        steps.ShouldBe(["evolution", "one ", "one two ", "one two"]);
    }

    [Test]
    public async Task NarratorMode_ShouldFinishTheText_WhenItBecomesInstantWhileSpeaking()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        List<string> updates = [];
        Task speaking = sut.SpeakAsync("one two three", updates.Add);

        // Act
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        await speaking;

        // Assert
        updates.ShouldBe(["one ", "one two three"]);
    }

    [Test]
    public async Task SpeakAsync_ShouldNotPause_WhenNothingIsAboutToHappen()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        using SpeakingSimulator sut = new();
        Stopwatch stopwatch = Stopwatch.StartNew();

        // Act
        await sut.SpeakAsync("one two three four five", _ => { });

        // Assert: 750 milliseconds, with room for a slow computer.
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(3500);
    }
}