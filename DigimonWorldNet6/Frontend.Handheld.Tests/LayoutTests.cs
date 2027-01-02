using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.TamerVision;
using DigimonWorld.Frontend.Common.Training;
using DigimonWorld.Frontend.Handheld.Controls;
using DigimonWorld.Frontend.Handheld.Inputs;
using DigimonWorld.Frontend.Handheld.Pages;
using Domain;
using Frontend.WPF.Tests.DigiRadar;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.Handheld.Tests;

/// <summary>The user must be able to read every text completely, also with the longest names and the highest numbers.</summary>
[TestFixture(1080, 1240)]
[TestFixture(1240, 1080)]
public sealed class LayoutTests(int width, int height)
{
    private readonly SortedSet<string> _problems = [];

    private MainViewModel _main = null!;
    private Window _window = null!;

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.EvolutionCalculator;
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
        UserDigimon.Instance.Set(DigimonName.Gabumon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
    }

    [AvaloniaTest]
    public void TamerVision_ShouldFit()
    {
        // Arrange
        Show(StartPage.TamerVision);
        TamerVisionViewModel page = (TamerVisionViewModel)_main.Page!;

        // Act
        page.CurrentHp = page.Hp = page.CurrentMp = page.Mp = 9999;
        page.Offense = page.Defence = page.Speed = page.Brains = 999;
        page.Happiness = page.Discipline = page.PoopingTimer = page.StarvationTimer = page.HungryTimer = -100;
        page.CareMistakes = page.Battles = page.EnergyLevel = page.Tiredness = page.TechniqueCount = 255;
        page.EvoAge = page.Age = 999;
        page.EvoReadyAge = 999;

        foreach (string active in (string[])["Active from 11 o'clock till 22 o'clock (Sunrise)", "Active until 19 o'clock and again after 10 o'clock (Baby1)"])
        {
            page.Active = active;

            foreach (DigimonName digimon in Enum.GetValues<DigimonName>().Where(name => name != DigimonName.None))
            {
                page.DigimonName = page.DigimonType = digimon.ToString();
                Check($"Tamer Vision {digimon}");
            }
        }

        Check("Tamer Vision");
        Finish();
    }

    [AvaloniaTest]
    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void EvoTree_ShouldFit(GameVariant variant)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);
        Show(StartPage.EvoTree);
        EvoTreePageViewModel page = (EvoTreePageViewModel)_main.Page!;

        // Act
        foreach (DigimonName digimon in Enum.GetValues<DigimonName>().Where(name => name != DigimonName.None))
        {
            UserDigimon.Instance.Set(digimon, 9999, 9999, 999, 999, 999, 999, 255, 99, -100, 100, 999, 58);
            UserDigimonEventHub.SignalProfileStatsSynchronized();
            UserDigimonEventHub.SignalParameterStatsSynchronized();
            UserDigimonEventHub.SignalConditionStatsSynchronized();
            page.ShowTreeCommand.Execute(null);
            Check($"Tree {digimon}");

            foreach (SpecialEvolutionInfo evolution in page.Tree.SpecialEvolutions.ToList())
            {
                page.ExplainCommand.Execute(evolution);
                Check($"Special {digimon} {evolution.Name}");
            }

            page.ShowEvolutionsCommand.Execute(null);
            Check($"Evolutions {digimon}");
        }

        Finish();
    }

    [AvaloniaTest]
    public void Button_ShouldHaveOneBackground_InEveryState([Values(":disabled", ":pressed", ":pointerover")] string state)
    {
        // Arrange
        Button button = new() { Content = new TextBlock { Text = "Vice" } };
        Window window = new() { Content = button };
        window.Show();

        // Act
        ((IPseudoClasses)button.Classes).Set(state, true);
        Dispatcher.UIThread.RunJobs();

        // Assert
        IBrush? background = button.GetVisualDescendants().OfType<ContentPresenter>().First().Background;
        (background is null or ISolidColorBrush { Color.A: 0 }).ShouldBeTrue();
        window.Close();
    }

    [AvaloniaTest]
    public void Calculator_ShouldFit()
    {
        Show(StartPage.EvolutionCalculator);
        CalculatorPageViewModel page = (CalculatorPageViewModel)_main.Page!;
        CheckInputs("Calculator", page.Groups);

        foreach (EvolutionResult result in Enum.GetValues<EvolutionResult>())
        {
            page.Calculator.JijimonText = JijimonEvolutionCalculatorNarratorText.EvolutionResultCalculated(result).Replace(JijimonEvolutionCalculatorNarratorText.ShowEvolutionResultKeyWord, string.Empty);
            Check($"Result {result}");
        }

        _main.ShowHistoricEvolutionsCommand.Execute(null);
        Check("Historic evolutions");
        Finish();
    }

    [AvaloniaTest]
    public void Training_ShouldFit([Values] bool isConnected)
    {
        // Arrange
        Show(StartPage.Training);
        TrainingViewModel page = (TrainingViewModel)_main.Page!;
        Dispatcher.UIThread.RunJobs();

        // Act
        typeof(MainViewModel).GetProperty(nameof(MainViewModel.IsConnected))!.SetValue(_main, isConnected);
        page.CanEdit = !isConnected;
        page.KabuterimonIsRecruited = page.KuwagamonIsRecruited = page.HasTrainingManual = true;
        (page.Energy, page.NextMove, page.MoveChance, page.MoveBrains) = ("100/100", "Prominence Beam", "25%", "998/999 (100 trainings)");
        page.SelectedFood = page.Foods[^1];
        page.SelectedEnergyFood = page.EnergyFoods[24];
        ScrollViewer[] parts = _window.GetVisualDescendants().OfType<ScrollViewer>().Where(view => view.Name is "TrainingsPart" or "UpgradesPart" or "MovesPart").ToArray();

        foreach (TrainingRowViewModel row in page.Rows)
        {
            row.IsUpgraded = true;
            row.Goal = row.Maximum;
        }

        foreach (DigimonName digimon in page.AvailableDigimon)
        {
            page.SelectedDigimon = digimon;
            (page.Tiredness, page.NextMove, page.MoveChance, page.MoveBrains) = ("69 (tired at 70)", "Ultimate Poop Hell", "25%", "998/999 (100 trainings)");

            foreach (ScrollViewer part in parts.Reverse())
            {
                parts.ToList().ForEach(other => other.IsVisible = other == part);
                Check($"{part.Name} {digimon}");
            }
        }

        foreach (FoodEnergy food in page.EnergyFoods)
        {
            page.SelectedEnergyFood = food;
            Check($"Training {food}");
        }

        // Assert
        ScrollViewer view = parts[0];
        view.Extent.Height.ShouldBeLessThanOrEqualTo(view.Viewport.Height + 1);
        Finish();
    }

    [AvaloniaTest]
    public async Task Menu_ShouldSlideWithItsArrows()
    {
        // Arrange
        Show(StartPage.EvolutionCalculator);
        Dispatcher.UIThread.RunJobs();
        TabBar menu = _window.GetVisualDescendants().OfType<TabBar>().Single();
        ScrollViewer viewer = menu.GetVisualDescendants().OfType<ScrollViewer>().First();
        Button left = menu.GetVisualDescendants().OfType<Button>().First(button => button.Name == "Left");
        Button right = menu.GetVisualDescendants().OfType<Button>().First(button => button.Name == "Right");
        (left.IsEnabled, right.IsEnabled).ShouldBe((false, true));

        // Act & Assert
        double end = viewer.Extent.Width - viewer.Viewport.Width;
        right.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        List<double> steps = await Slide(viewer, end);
        steps.ShouldBeInOrder();
        steps.ShouldContain(step => step > 1 && step < end - 1, "the menu jumps");
        (left.IsEnabled, right.IsEnabled).ShouldBe((true, false));

        left.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        (await Slide(viewer, 0)).ShouldBeInOrder(SortDirection.Descending);
        Finish();

        // A start page at the end is in view.
        Show(StartPage.Training);
        Dispatcher.UIThread.RunJobs();
        _window.GetVisualDescendants().OfType<TabBar>().Single().GetVisualDescendants().OfType<ScrollViewer>().First().Offset.X.ShouldBeGreaterThan(0);
        Finish();
    }

    [AvaloniaTest]
    public void Training_ShouldOnlyLookLikeAChoice_WhenTheUserCanChoose([Values] bool isConnected)
    {
        // Arrange
        Show(StartPage.Training);
        Dispatcher.UIThread.RunJobs();

        // Act
        ((TrainingViewModel)_main.Page!).CanEdit = !isConnected;
        Dispatcher.UIThread.RunJobs();

        // Assert - the food of the total can always be chosen
        ComboBox[] boxes = _window.GetVisualDescendants().OfType<ComboBox>().ToArray();
        boxes.Select(box => box.GetVisualDescendants().OfType<Control>().Single(control => control.Name == "Arrow").IsVisible).ShouldBe([!isConnected, !isConnected, true]);
        Finish();
    }

    [AvaloniaTest]
    public void CheatSheet_ShouldFit()
    {
        Show(StartPage.CheatSheet);
        CheatSheetPageViewModel page = (CheatSheetPageViewModel)_main.Page!;

        foreach (Choice section in page.Sections)
        {
            section.SelectCommand.Execute(null);
            CheckInputs($"Cheat Sheet {section.Text}", page.Groups);

            // The lists of the inventory all have the same items.
            foreach (ComboBox list in _window.GetVisualDescendants().OfType<ComboBox>().Where(list => list.IsEffectivelyVisible).Take(2).ToList())
            {
                foreach (object? option in list.Items.ToList())
                {
                    list.SelectedItem = option;
                    Check($"{section.Text} list");
                }
            }
        }

        Finish();
    }

    [AvaloniaTest]
    public void OtherScreens_ShouldFit()
    {
        Show(StartPage.EvolutionCalculator);
        Check("Not connected");
        EmulatorLinkEventHub.SignalEmulatorWaitsForSave(true);
        Check("No save yet");
        _main.ConnectionText.ShouldStartWith("Game found");
        EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);
        Check("Not connected again");
        _main.ConnectionText.ShouldStartWith("Not connected");
        EmulatorLinkEventHub.SignalEmulatorInvalidRomDetected();
        EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);
        Check("Wrong game");
        _main.ConnectionText.ShouldStartWith("This game is not");
        _main.Tabs.Single(tab => tab.Name == "Digi-Radar").SelectCommand.Execute(null);
        Check("Digi-Radar without a file");
        _main.Tabs.Single(tab => tab.Name == "Settings").SelectCommand.Execute(null);
        Check("Settings");
        _main.ShowAboutCommand.Execute(null);
        Check("About");
        _main.HideAboutCommand.Execute(null);
        _main.ConnectCommand.Execute(null);
        Check("Help");
        Finish();
    }

    [AvaloniaTest]
    public void DigiRadar_ShouldFit()
    {
        using FakeDisc disc = new();
        UserConfigurationManager.DigiRadarConfig.DiscPath = disc.Path;
        Show(StartPage.DigiRadar);
        DigiRadarPageViewModel page = (DigiRadarPageViewModel)_main.Page!;
        SpinWait.SpinUntil(() =>
        {
            Dispatcher.UIThread.RunJobs();

            return !page.IsReading;
        }, TimeSpan.FromSeconds(10)).ShouldBeTrue();
        page.HasDisc.ShouldBeTrue();

        foreach (string area in page.Areas.ToList())
        {
            page.SelectedArea = area;
            page.ShowScreensCommand.Execute(null);
            Check($"Digi-Map {area}");

            foreach (ScreenOption screen in page.Screens.ToList())
            {
                page.SelectedScreen = screen;
                page.ShowListsCommand.Execute(null);
                Check($"Information {area} {screen}");
            }
        }

        Finish();
    }

    private void CheckInputs(string name, IReadOnlyList<InputGroup> groups)
    {
        foreach (NumberInput input in groups.SelectMany(group => group.Inputs).OfType<NumberInput>())
        {
            input.Value = input.Maximum;
            Dispatcher.UIThread.RunJobs();
        }

        Check(name);

        foreach (NumberInput input in groups.SelectMany(group => group.Inputs).OfType<NumberInput>())
        {
            _main.NumberPad.Open(input);
            Check($"Number pad {input.Label}");
            Enumerable.Repeat("9", 12).ToList().ForEach(_main.NumberPad.PressCommand.Execute);
            Check($"Number pad {input.Label} with a wrong number");
            _main.NumberPad.CancelCommand.Execute(null);
        }
    }

    private void Check(string name)
    {
        Dispatcher.UIThread.RunJobs();

        foreach (string problem in LayoutCheck.FindProblems(_window))
        {
            _problems.Add($"{name}: {problem}");
        }
    }

    private void Show(StartPage page)
    {
        _problems.Clear();
        UserConfigurationManager.GeneralConfig.StartPage = page;
        _main = new MainViewModel();
        _window = new Window { Width = width / 2.0, Height = height / 2.0, Content = new MainView { DataContext = _main } };
        _window.Show();
    }

    private void Finish()
    {
        _window.Close();
        _main.Dispose();
        _problems.ShouldBeEmpty(string.Join(Environment.NewLine, _problems.Prepend("")));
    }

    private static async Task<List<double>> Slide(ScrollViewer viewer, double target)
    {
        List<double> steps = [];
        Stopwatch time = Stopwatch.StartNew();

        while (Math.Abs(viewer.Offset.X - target) > 0.5)
        {
            time.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5), "the menu does not arrive");
            await Task.Delay(10);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            steps.Add(viewer.Offset.X);
        }

        return steps;
    }
}