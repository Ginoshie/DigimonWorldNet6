using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Models;
using DigimonWorld.Frontend.Common.TamerVision;
using DigimonWorld.Frontend.Handheld;
using DigimonWorld.Frontend.Handheld.Inputs;
using DigimonWorld.Frontend.Handheld.Pages;
using DigimonWorld.Frontend.Handheld.Setup;
using Domain;
using Frontend.WPF.Tests.DigiRadar;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class MainViewTests
{
    private MainViewModel _sut = null!;
    private Window _window = null!;

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.EvolutionCalculator;
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
    }

    [AvaloniaTest]
    public void EveryPage_ShouldBeShownWithoutBindingProblems()
    {
        // Arrange
        Show();

        // Act
        foreach (PageTab tab in _sut.Tabs)
        {
            tab.SelectCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
        }

        _sut.ConnectCommand.Execute(null);
        _sut.ShowHistoricEvolutionsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        _sut.Tabs.ShouldAllBe(tab => tab.IsOpened);
        TestSetup.BindingProblems.ShouldBeEmpty();
        Close();
    }

    [AvaloniaTest]
    [TestCase(StartPage.TamerVision, "Tamer Vision")]
    [TestCase(StartPage.EvolutionCalculator, "Calculator")]
    [TestCase(StartPage.EvoTree, "Evo Tree")]
    [TestCase(StartPage.DigiRadar, "Digi-Radar")]
    [TestCase(StartPage.CheatSheet, "Cheat Sheet")]
    [TestCase(StartPage.DigiWiki, "Calculator")]
    public void FirstPage_ShouldBeTheOneOfTheSettings(StartPage startPage, string expected)
    {
        // Arrange
        UserConfigurationManager.GeneralConfig.StartPage = startPage;

        // Act
        Show();

        // Assert
        _sut.Tabs.Single(tab => tab.IsSelected).Name.ShouldBe(expected);
        Close();
    }

    [AvaloniaTest]
    public void CheatSheet_ShouldShowTheChosenSection_AlsoWhenTheUserComesBackToTheFirstOne()
    {
        // Arrange
        using CheatSheetPageViewModel page = new();
        IReadOnlyList<InputGroup> first = page.Groups;

        foreach (Choice section in page.Sections.Skip(1).Append(page.Sections[0]))
        {
            // Act
            section.SelectCommand.Execute(null);

            // Assert
            page.Sections.Single(other => other.IsSelected).ShouldBe(section);
            (page.Groups == first).ShouldBe(section == page.Sections[0]);
        }
    }

    [AvaloniaTest]
    [TestCase("Active from 4 o'clock till 19 o'clock (Day)")]
    [TestCase("Active until 19 o'clock and again after 10 o'clock (Baby1)")]
    public void TamerVision_ShouldShowTheWholeActiveTime(string text)
    {
        // Arrange
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.TamerVision;
        Show();

        // Act
        ((TamerVisionViewModel)_sut.Page!).Active = text;
        Dispatcher.UIThread.RunJobs();

        // Assert
        TextBlock active = _window.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text);
        active.TextLayout.TextLines.ShouldAllBe(line => !line.HasCollapsed && !line.HasOverflowed);
        active.Bounds.Height.ShouldBeGreaterThanOrEqualTo(active.TextLayout.Height);
        Close();
    }

    [AvaloniaTest]
    public void NumberPad_ShouldChangeTheStat_WhenANumberIsSaved()
    {
        // Arrange
        Show();
        CalculatorPageViewModel page = (CalculatorPageViewModel)_sut.Page!;
        NumberInput hp = (NumberInput)page.Groups[0].Inputs[0];

        // Act
        _sut.NumberPad.Open(hp);
        _sut.NumberPad.PressCommand.Execute("1");
        _sut.NumberPad.PressCommand.Execute("5");
        _sut.NumberPad.SaveCommand.Execute(null);

        // Assert
        page.Calculator.Hp.ShouldBe("15");
        hp.Text.ShouldBe("15");
        _sut.NumberPad.IsShown.ShouldBeFalse();
        Close();
    }

    [AvaloniaTest]
    public void NumberPad_ShouldOpenForTheNumber_WhenItIsTapped()
    {
        // Arrange
        Show();
        Button button = _window.GetVisualDescendants().OfType<Button>().First(button => button.DataContext is NumberInput { Label: "Speed" });

        // Act
        Tap(button);

        // Assert
        (_sut.NumberPad.IsShown, _sut.NumberPad.Input).ShouldBe((true, (NumberInput)button.DataContext!));
        Close();
    }

    [AvaloniaTest]
    public void SyncScreen_ShouldTurnOffAndOn_WhenItIsTapped()
    {
        // Arrange
        Show();
        _sut.Tabs[3].SelectCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)_sut.Page!;
        Button button = _window.GetLogicalDescendants().OfType<Button>().Single(button => button.GetLogicalDescendants().OfType<Border>().Any(border => border.Classes.Contains("tickBox")));
        bool original = page.SyncScreen;

        // Act & Assert
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        page.SyncScreen.ShouldBe(!original);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        page.SyncScreen.ShouldBe(original);
        Close();
    }

    [AvaloniaTest]
    public void NumberPad_ShouldStayOpen_WhenTheNumberIsTooHigh()
    {
        // Arrange
        Show();
        NumberInput hp = (NumberInput)((CalculatorPageViewModel)_sut.Page!).Groups[0].Inputs[0];
        string original = hp.Text;

        // Act
        _sut.NumberPad.Open(hp);
        "99999".ToList().ForEach(digit => _sut.NumberPad.PressCommand.Execute(digit.ToString()));
        _sut.NumberPad.SaveCommand.Execute(null);

        // Assert
        _sut.NumberPad.IsShown.ShouldBeTrue();
        _sut.NumberPad.IsValid.ShouldBeFalse();
        hp.Text.ShouldBe(original);
        Close();
    }

    [AvaloniaTest]
    public void Setting_ShouldBeSaved_WhenItIsChosen()
    {
        // Arrange
        Show();
        _sut.Tabs[^1].SelectCommand.Execute(null);
        ChoiceInput startPage = (ChoiceInput)((SettingsViewModel)_sut.Page!).Groups[0].Inputs[0];

        // Act
        startPage.Choices.Single(choice => choice.Text == "Evo Tree").SelectCommand.Execute(null);

        // Assert
        UserConfigurationManager.GeneralConfig.StartPage.ShouldBe(StartPage.EvoTree);
        File.ReadAllText(UserConfigurationManager.ConfigFilePath).ShouldContain("StartPage");
        startPage.Choices.Single(choice => choice.IsSelected).Text.ShouldBe("Evo Tree");
        Close();
    }

    [AvaloniaTest]
    public void About_ShouldShowTheVersionOfTheApp_UntilItIsClosed()
    {
        // Arrange
        string original = HandheldPlatform.Version;
        HandheldPlatform.Version = "12.34.56";

        try
        {
            Show();
            _sut.Tabs[^1].SelectCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();
            AboutView about = _window.GetVisualDescendants().OfType<AboutView>().Single();

            // Act & Assert
            about.IsVisible.ShouldBeFalse();
            Tap(FindButton(_window, AboutText.ABOUT_AND_CREDITS));
            about.IsVisible.ShouldBeTrue();
            about.GetVisualDescendants().OfType<TextBlock>().Select(block => block.Text).ShouldContain("12.34.56");

            Tap(FindButton(about, "Close"));
            about.IsVisible.ShouldBeFalse();
            Close();
        } finally
        {
            HandheldPlatform.Version = original;
        }

        static Button FindButton(Visual parent, string text) =>
            parent.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && button.GetVisualDescendants().OfType<TextBlock>().Any(block => block.Text == text));
    }

    [AvaloniaTest]
    public void DigiRadar_ShouldShowTheScreensOfTheFile_WhenTheUserChoosesOne()
    {
        // Arrange
        using FakeDisc disc = new();
        Show();
        _sut.Tabs[3].SelectCommand.Execute(null);
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)_sut.Page!;
        page.HasDisc.ShouldBeFalse();
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(disc.Path);

        // Act
        page.ShowGameFileCommand.Execute(null);
        WaitUntilRead(page);
        page.ShowListsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        page.ShowScreensCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        page.HasDisc.ShouldBeTrue();
        page.FileProblem.ShouldBeEmpty();
        page.Map.ShouldNotBeNull();
        TestSetup.BindingProblems.ShouldBeEmpty();
        Close();
    }

    [AvaloniaTest]
    public void DigiRadar_ShouldTellWhatIsWrong_WhenTheFileIsAnotherRegion()
    {
        // Arrange
        using FakeDisc disc = new(programName: "SLES_029.14");
        Show();
        _sut.Tabs[3].SelectCommand.Execute(null);
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)_sut.Page!;
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(disc.Path);

        // Act
        page.ShowGameFileCommand.Execute(null);
        WaitUntilRead(page);

        // Assert
        page.HasDisc.ShouldBeFalse();
        page.FileProblem.ShouldContain("PAL");
        Close();
    }

    [AvaloniaTest]
    public void DigiRadar_ShouldOpenTheFileOfTheLastTime()
    {
        // Arrange
        using FakeDisc disc = new();
        UserConfigurationManager.DigiRadarConfig.DiscPath = disc.Path;
        Show();

        // Act
        _sut.Tabs[3].SelectCommand.Execute(null);
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)_sut.Page!;
        page.IsReading.ShouldBeTrue();
        page.AsksForFile.ShouldBeFalse();
        WaitUntilRead(page);

        // Assert
        page.HasDisc.ShouldBeTrue();
        page.IsReading.ShouldBeFalse();
        Close();
    }

    [AvaloniaTest]
    public void HistoricEvolutions_ShouldRememberTheDigimon_WhenItIsTapped()
    {
        // Arrange
        Session.HistoricEvolutions.Clear();
        Show();
        _sut.ShowHistoricEvolutionsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Button button = _window.GetVisualDescendants().OfType<Button>().First(button => button.Classes.Contains("historic"));
        DigimonName digimon = ((DigimonIcon)button.DataContext!).DigimonName;

        // Act
        Tap(button);

        // Assert
        Session.HistoricEvolutions.ShouldBe([digimon]);
        button.Classes.ShouldContain("selected");

        Tap(button);
        Session.HistoricEvolutions.ShouldBeEmpty();
        button.Classes.ShouldNotContain("selected");
        Close();
    }

    /// <summary>Taps everywhere in a fixed order, like a player who is in a hurry.</summary>
    [AvaloniaTest]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void Tapping_ShouldNeverCrash(int seed)
    {
        // Arrange
        const int TAPS = 1500;
        Random random = new(seed);
        Show();
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(null);

        // Act & Assert
        for (int i = 0; i < TAPS; i++)
        {
            bool isMenu = random.Next(5) == 0;
            Point place = new(random.NextDouble() * _window.Width, isMenu ? _window.Height - 20 : random.NextDouble() * _window.Height);
            Tap(place);
        }

        TestSetup.BindingProblems.ShouldBeEmpty();
        Close();
    }

    private void Tap(Control control) => Tap(control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), _window)!.Value);

    private void Tap(Point place)
    {
        _window.MouseDown(place, MouseButton.Left);
        _window.MouseUp(place, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void WaitUntilRead(DigiRadarPageViewModel page)
    {
        SpinWait.SpinUntil(() =>
        {
            Dispatcher.UIThread.RunJobs();

            return !page.IsReading;
        }, TimeSpan.FromSeconds(10)).ShouldBeTrue();
    }

    private void Show()
    {
        TestSetup.BindingProblems.Clear();
        _sut = new MainViewModel();
        _window = new Window { Width = 620, Height = 540, Content = new MainView { DataContext = _sut } };
        _window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    private void Close()
    {
        _window.Close();
        _sut.Dispose();
    }
}