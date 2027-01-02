using System.Windows.Input;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.EvolutionCalculator;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.Common.TamerVision;
using DigimonWorld.Frontend.Common.Training;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki.UserControls.Home;
using DigimonWorld.Frontend.WPF.Windows.MusicPlayer;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Controls;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class RepeatIntroductionTests
{
    private NarratorMode _originalMode;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _originalMode = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode;
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
    }

    [TearDown]
    public void TearDown() => UserConfigurationManager.SetNarratorMode(_originalMode);

    private static IEnumerable<TestCaseData> Narrators()
    {
        yield return Narrator("Jijimon", () => new EvolutionCalculatorViewModel(), sut => sut.JijimonText, sut => sut.RepeatIntroductionCommand, JijimonEvolutionCalculatorNarratorText.INTRO_TEXT);
        yield return Narrator("Piximon", () => new CheatSheetViewModel(), sut => sut.PiximonText, sut => sut.RepeatIntroductionCommand, PiximonCheatSheetNarratorText.INTRO_TEXT);
        yield return Narrator("Analogman", () => new TamerVisionViewModel(), sut => sut.AnalogmanText, sut => sut.RepeatIntroductionCommand, AnalogmanTamerVisionNarratorText.INTRO_TEXT);
        yield return Narrator("Gabumon", () => new EvoTreeHelperViewModel(), sut => sut.GabumonText, sut => sut.RepeatIntroductionCommand, GabumonEvoTreeHelperNarratorText.EMULATOR_NOT_CONNECTED_TEXT);
        yield return Narrator("Kabuterimon", () => new TrainingViewModel(), sut => sut.KabuterimonText, sut => sut.RepeatIntroductionCommand, KabuterimonTrainingNarratorText.INTRO_TEXT);
        yield return Narrator("Giromon", () => new MusicPlayerViewModel(null!), sut => sut.GiromonText, sut => sut.RepeatIntroductionCommand, GiromonMusicPlayerNarratorText.IntroText);
        yield return Narrator("Shellmon", () => new HomeViewModel((text, update) => update(text), () => { }), sut => sut.ShellmonText, sut => sut.RepeatIntroductionCommand, ShellmonDigiWikiNarratorText.HomeScreen.INTRO_TEXT);
        yield return Narrator("Andromon", CreateAndromon, sut => sut.Text, sut => sut.RepeatIntroductionCommand, AndromonMapNarratorText.ROUTES_TEXT);
    }

    [TestCaseSource(nameof(Narrators))]
    public void RepeatIntroductionCommand_ShouldSayTheFirstTextAgain(Func<BaseViewModel> create, Func<BaseViewModel, string> getText, Func<BaseViewModel, ICommand> getCommand, string expected)
    {
        // Arrange
        BaseViewModel sut = create();
        using IDisposable? disposable = sut as IDisposable;
        int changes = 0;
        string textBefore = getText(sut);
        sut.PropertyChanged += (_, _) => changes += getText(sut) == expected ? 1 : 0;

        // Act
        getCommand(sut).Execute(null);

        // Assert
        getText(sut).ShouldBe(expected);
        (changes > 0 || textBefore == expected).ShouldBeTrue();
    }

    [Test]
    public void RepeatIntroductionCommand_ShouldShowTheResult_WhenJijimonWasStillTellingAboutIt()
    {
        // Arrange
        using EvolutionCalculatorViewModel sut = new();
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        sut.SetEvolutionResult.Execute(null);
        List<string?> changes = [];
        sut.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        sut.RepeatIntroductionCommand.Execute(null);

        // Assert
        changes.ShouldContain(nameof(sut.EvolutionResult));
    }

    private static AndromonNarratorViewModelComponent CreateAndromon()
    {
        AndromonNarratorViewModelComponent andromon = new();
        andromon.Say(AndromonMapNarratorText.ROUTES_TEXT);

        return andromon;
    }

    private static TestCaseData Narrator<T>(string name, Func<T> create, Func<T, string> getText, Func<T, ICommand> getCommand, string expected) where T : BaseViewModel
        => new TestCaseData((Func<BaseViewModel>)create, (Func<BaseViewModel, string>)(sut => getText((T)sut)), (Func<BaseViewModel, ICommand>)(sut => getCommand((T)sut)), expected).SetName($"Repeat {name}");
}