using System.Reactive;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Navigation;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;
using Frontend.WPF.Tests.DigiRadar;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Panes;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class PaneTests
{
    private readonly List<IDisposable> _disposables = [];
    private UserControl? _shown;
    private int _syncCount;

    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetNarratorMode(NarratorMode.Speech);
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.EvolutionCalculator;
        _disposables.ForEach(disposable => disposable.Dispose());
        _disposables.Clear();
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    private static bool IsAt(double offset, double target) => Math.Abs(offset - target) < 0.001;

    private static T? FindChild<T>(DependencyObject parent, Func<T, bool> isMatch) where T : DependencyObject => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
        .Select(index => VisualTreeHelper.GetChild(parent, index))
        .Select(child => child is T match && isMatch(match) ? match : FindChild(child, isMatch))
        .FirstOrDefault(child => child is not null);

    private T Track<T>(T disposable) where T : IDisposable
    {
        _disposables.Add(disposable);

        return disposable;
    }

    [Test]
    public void LeftPane_ShouldSlideOpenAndClosed_WhenToggled()
    {
        // Arrange
        NavigationLeftPaneViewModelComponent sut = Track(new NavigationLeftPaneViewModelComponent(_ => { }));
        sut.PaneOffset.ShouldBe(216);

        // Act & Assert
        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, 12), "the pane is open");

        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, 216), "the pane is closed");
    }

    [Test]
    public void LeftPane_ShouldMoveSmoothlyBack_WhenClosedWhileStillOpening()
    {
        // Arrange
        NavigationLeftPaneViewModelComponent sut = Track(new NavigationLeftPaneViewModelComponent(_ => { }));
        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => sut.PaneOffset < 160, "the pane is opening");
        List<double> offsets = [];
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(sut.PaneOffset))
            {
                offsets.Add(sut.PaneOffset);
            }
        };

        // Act
        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, 216), "the pane is closed");

        // Assert
        offsets.ShouldBeInOrder();
    }

    [Test]
    public void LeftPane_ShouldShowItsViewAndReuseIt_WhenNavigating()
    {
        // Arrange
        NavigationLeftPaneViewModelComponent sut = Track(new NavigationLeftPaneViewModelComponent(view => _shown = view));
        (ICommand Command, string View)[] navigation =
        [
            (sut.ShowDigiWikiCommand, "DigiWikiUserControl"),
            (sut.ShowTamerVisionCommand, "TamerVisionUserControl"),
            (sut.ShowEvoTreeHelperCommand, "EvoTreeHelperUserControl"),
            (sut.ShowDigiRadarCommand, "DigiRadarUserControl"),
            (sut.ShowCheatSheetCommand, "CheatSheetUserControl"),
            (sut.ShowTrainingCommand, "TrainingUserControl"),
            (sut.ShowEvolutionCalculatorCommand, "EvolutionCalculatorUserControl")
        ];

        foreach ((ICommand command, string view) in navigation)
        {
            // Act
            command.Execute(null);
            UserControl? first = _shown;
            command.Execute(null);

            // Assert
            _shown!.GetType().Name.ShouldBe(view);
            _shown.ShouldBeSameAs(first);
        }

        _shown.ShouldBeSameAs(sut.InitialContent);

        foreach (ICommand command in navigation.Select(item => item.Command))
        {
            command.Execute(null);
            (_shown!.DataContext as IDisposable)?.Dispose();
        }
    }

    [TestCase(StartPage.EvolutionCalculator, "EvolutionCalculatorUserControl", true)]
    [TestCase(StartPage.DigiWiki, "DigiWikiUserControl", false)]
    [TestCase(StartPage.TamerVision, "TamerVisionUserControl", true)]
    [TestCase(StartPage.EvoTree, "EvoTreeHelperUserControl", true)]
    [TestCase(StartPage.DigiRadar, "DigiRadarUserControl", false)]
    [TestCase(StartPage.CheatSheet, "CheatSheetUserControl", false)]
    [TestCase(StartPage.Training, "TrainingUserControl", false)]
    public void MainWindow_ShouldOpenTheStartPageWithItsPane_WhenStarted(StartPage startPage, string view, bool usesHistoricEvolutions)
    {
        // Arrange
        UserConfigurationManager.GeneralConfig.StartPage = startPage;

        // Act
        MainWindowViewModel sut = Track(new MainWindowViewModel(new Window()));

        // Assert
        sut.CurrentSelectedMainWindowContent.GetType().Name.ShouldBe(view);
        sut.BottomPaneViewModelComponent.PaneEnabled.ShouldBe(usesHistoricEvolutions);
        sut.BottomPaneViewModelComponent.PaneIsHidden.ShouldBe(!usesHistoricEvolutions);
        sut.AreaOverviewPaneViewModelComponent.DigiRadarIsShown.ShouldBe(startPage == StartPage.DigiRadar);
        (sut.CurrentSelectedMainWindowContent.DataContext as IDisposable)?.Dispose();
    }

    [Test]
    public void ShowPage_ShouldSpeakAgain_WhenTheUserComesBack()
    {
        // Arrange
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        NavigationLeftPaneViewModelComponent sut = Track(new NavigationLeftPaneViewModelComponent(page => _shown = page));
        sut.ShowDigiRadarCommand.Execute(null);
        using DigiRadarViewModel radar = (DigiRadarViewModel)_shown!.DataContext;
        List<string> texts = [];
        radar.Andromon.PropertyChanged += (_, _) => texts.Add(radar.Andromon.Text);

        // Act
        sut.ShowDigiRadarCommand.Execute(null);
        int textsOnTheSamePage = texts.Count;
        sut.ShowEvolutionCalculatorCommand.Execute(null);
        sut.ShowDigiRadarCommand.Execute(null);

        // Assert
        textsOnTheSamePage.ShouldBe(0);
        texts.ShouldBe([string.Empty, radar.Andromon.FullText]);
    }

    [Test]
    public void Menu_ShouldOnlyMarkTheButtonOfTheOpenPage_WhenNavigating()
    {
        // Arrange
        MainWindow window = new() { Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        NavigationLeftPaneViewModelComponent pane = ((MainWindowViewModel)window.DataContext).LeftPaneViewModelComponent;
        NavigationUserControl menu = new() { DataContext = window.DataContext };
        List<ContentControl> buttons = ((Panel)((Grid)menu.Content).Children[0]).Children.OfType<ContentControl>().ToList();
        window.Content = menu;
        window.Show();
        ICommand[] commands =
        [
            pane.ShowDigiWikiCommand, pane.ShowTamerVisionCommand, pane.ShowEvoTreeHelperCommand, pane.ShowDigiRadarCommand, pane.ShowCheatSheetCommand, pane.ShowTrainingCommand, pane.ShowEvolutionCalculatorCommand
        ];

        // Act & Assert
        MarkedButton().ShouldBe(0);

        foreach (ICommand command in commands)
        {
            command.Execute(null);
            UiThread.ProcessQueue();
            Button button = (Button)((UserControl)buttons[MarkedButton()].Content).Content;
            button.Command.ShouldBeSameAs(command);
        }

        window.Close();

        int MarkedButton() => buttons.IndexOf(buttons.Where(button => ((Border)VisualTreeHelper.GetChild(button, 0)).Effect is not null).ShouldHaveSingleItem());
    }

    [Test]
    public void RightPane_ShouldOnlyBeAvailable_WhenConnectedInManualMode()
    {
        // Arrange
        EmulatorLinkRightPaneViewModelComponent sut = Track(new EmulatorLinkRightPaneViewModelComponent());

        // Act & Assert
        sut.PaneEnabled.ShouldBeFalse();
        sut.CurrentEmulatorLinkModeText.ShouldBe("Emulator mode: No connection");
        sut.CurrentEmulatorLinkModeBrush.ShouldBe(Brushes.Red);

        sut.EmulatorConnected = true;
        sut.PaneEnabled.ShouldBeFalse();
        sut.CurrentEmulatorLinkModeText.ShouldBe("Emulator mode: Auto");
        sut.CurrentEmulatorLinkModeBrush.ShouldBe(Brushes.Green);

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        sut.PaneEnabled.ShouldBeTrue();
        sut.CurrentEmulatorLinkModeText.ShouldBe("Emulator mode: Manual");
        sut.CurrentEmulatorLinkModeBrush.ShouldBe(Brushes.Yellow);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -420), "the closed pane is shown");
        sut.PaneIsClosed.ShouldBeTrue();

        sut.ToggleRightPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -12), "the pane is open");
        sut.PaneIsClosed.ShouldBeFalse();
    }

    [Test]
    public void RightPane_ShouldSlideIntoView_WhenEmulatorConnectsOnBackgroundThread()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        EmulatorLinkRightPaneViewModelComponent sut = Track(new EmulatorLinkRightPaneViewModelComponent());

        // Act
        Task.Run(() => sut.EmulatorConnected = true).GetAwaiter().GetResult();

        // Assert
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -420), "the closed pane is shown");
    }

    [Test]
    public void BottomPane_ShouldOnlyShowSyncButtons_WhenOpenAndConnectedInManualMode()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());

        // Act & Assert
        sut.ToggleBottomPaneCommand.Execute(null);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();

        sut.EmulatorConnected = true;
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeTrue();
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -12) && IsAt(sut.EmulatorButtonSectionOffset, -12), "the pane and the buttons are shown");
        sut.PaneIsClosed.ShouldBeFalse();

        sut.ToggleBottomPaneCommand.Execute(null);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -475), "the pane is closed");
        sut.PaneIsClosed.ShouldBeTrue();
    }

    [Test]
    public void ClosedBottomPane_ShouldTakeNoSpace_ExceptForItsLabel()
    {
        // Arrange
        const double SMALL_SCREEN_HEIGHT = 768;
        MainWindow window = new() { Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        HistoricEvolutionsBottomPaneViewModelComponent pane = ((MainWindowViewModel)window.DataContext).BottomPaneViewModelComponent;

        // Act & Assert
        window.MaxHeight = SMALL_SCREEN_HEIGHT;
        window.Show();
        double openHeight = GetHeight();
        UiThread.WaitUntil(() => GetHeight() < openHeight - 474, "the closed pane takes no space");
        double closedHeight = GetHeight();
        pane.ToggleBottomPaneCommand.Execute(null);
        UiThread.WaitUntil(() => GetHeight() > closedHeight + 474, "the pane has space to open");
        window.Close();

        // Windows makes the window itself never higher than a small screen, such as the one of the server that runs the tests.
        double GetHeight()
        {
            UIElement content = (UIElement)window.Content;
            content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            return content.DesiredSize.Height;
        }
    }

    [Test]
    public void BottomPane_ShouldOnlyBeThere_WhenThePageUsesTheHistoricEvolutions()
    {
        // Arrange
        MainWindow window = new() { Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext;
        NavigationLeftPaneViewModelComponent menu = viewModel.LeftPaneViewModelComponent;
        HistoricEvolutionsBottomPaneViewModelComponent pane = viewModel.BottomPaneViewModelComponent;
        pane.PaneEnabled.ShouldBeTrue();
        window.Show();
        UiThread.ProcessQueue();

        // Act & Assert
        foreach (ICommand command in new[] { menu.ShowDigiWikiCommand, menu.ShowDigiRadarCommand, menu.ShowCheatSheetCommand })
        {
            command.Execute(null);
            UiThread.WaitUntil(() => !pane.PaneEnabled, "the page without the pane is shown");
        }

        UiThread.WaitUntil(() => IsAt(pane.PaneOffset, -525), "the pane is hidden");
        pane.PaneIsClosed.ShouldBeTrue();

        foreach (ICommand command in new[] { menu.ShowTamerVisionCommand, menu.ShowEvoTreeHelperCommand, menu.ShowEvolutionCalculatorCommand })
        {
            command.Execute(null);
            UiThread.WaitUntil(() => pane.PaneEnabled, "the page with the pane is shown");
        }

        UiThread.WaitUntil(() => IsAt(pane.PaneOffset, -475), "only the label is shown");
        window.Close();
    }

    [Test]
    public void BottomPane_ShouldWaitForThePage_WhenAnotherPageIsStillSliding()
    {
        Assume.That(SystemParameters.ClientAreaAnimation, "Windows shows animations");

        // Arrange
        MainWindow window = new() { Left = -8000, Top = 0, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        MainWindowViewModel viewModel = (MainWindowViewModel)window.DataContext;
        window.Show();
        UiThread.ProcessQueue();
        viewModel.LeftPaneViewModelComponent.ShowTamerVisionCommand.Execute(null);

        // Act
        viewModel.LeftPaneViewModelComponent.ShowDigiWikiCommand.Execute(null);

        // Assert
        viewModel.BottomPaneViewModelComponent.PaneEnabled.ShouldBeTrue();
        UiThread.WaitUntil(() => !viewModel.BottomPaneViewModelComponent.PaneEnabled, "the pane leaves with the page");
        window.Close();
    }

    [Test]
    public void AreaOverview_ShouldOnlyBeThere_WhenTheDigiRadarHasAGameFile()
    {
        // Arrange
        using FakeDisc disc = new();
        using DigiRadarViewModel digiRadar = new();
        DigiRadarUserControl page = new() { DataContext = digiRadar };
        AreaOverviewBottomPaneViewModelComponent sut = Track(new AreaOverviewBottomPaneViewModelComponent());

        // Act & Assert
        sut.ShowPage(page);
        sut.PaneEnabled.ShouldBeFalse();

        digiRadar.OpenDisc(disc.Path);
        sut.PaneEnabled.ShouldBeTrue();

        sut.ShowPage(new UserControl());
        sut.PaneEnabled.ShouldBeFalse();
        sut.DigiRadar.ShouldBeSameAs(digiRadar);

        sut.ShowPage(page);
        sut.PaneEnabled.ShouldBeTrue();
        digiRadar.UnloadDisc();
        sut.PaneEnabled.ShouldBeFalse();
    }

    [Test]
    public void AreaOverview_ShouldOpenTheScreen_WhenItsPictureIsSelected()
    {
        // Arrange
        using FakeDisc disc = new();
        using DigiRadarViewModel digiRadar = new();
        AreaOverviewBottomPaneViewModelComponent pane = Track(new AreaOverviewBottomPaneViewModelComponent());
        digiRadar.OpenDisc(disc.Path);
        pane.ShowPage(new DigiRadarUserControl { DataContext = digiRadar });
        AreaOverviewBottomPane view = new() { DataContext = pane };
        view.Measure(new Size(2000, 2000));
        view.Arrange(new Rect(0, 0, 2000, 2000));
        UiThread.ProcessQueue();
        ListBox screens = FindChild<ListBox>(view, list => list.ItemsSource == digiRadar.Places)!;
        screens.SelectedIndex.ShouldBe(0);

        // Act & Assert
        screens.SelectedIndex = 1;
        digiRadar.SelectedScreen.ShouldBe(digiRadar.Screens[1]);

        digiRadar.SelectedArea = "Canyon";
        screens.Items.Count.ShouldBe(1);
        screens.SelectedItem.ShouldBe(digiRadar.SelectedPlace);
        digiRadar.SelectedScreen.ShouldNotBeNull();
    }

    [Test]
    public void AreaOverview_ShouldKeepTheSelection_WhenAnotherVersionIsSelected()
    {
        // Arrange
        using FakeDisc disc = new(hasVersions: true);
        using DigiRadarViewModel digiRadar = new();
        AreaOverviewBottomPaneViewModelComponent pane = Track(new AreaOverviewBottomPaneViewModelComponent());
        digiRadar.OpenDisc(disc.Path);
        pane.ShowPage(new DigiRadarUserControl { DataContext = digiRadar });
        AreaOverviewBottomPane view = new() { DataContext = pane };
        view.Measure(new Size(2000, 2000));
        view.Arrange(new Rect(0, 0, 2000, 2000));
        UiThread.ProcessQueue();
        ListBox versions = FindChild<ListBox>(view, list => list.ItemsSource == digiRadar.Versions)!;
        versions.SelectedIndex.ShouldBe(0);

        // Act & Assert
        versions.SelectedIndex = 1;
        digiRadar.SelectedScreen.ShouldBe(digiRadar.Screens[1]);

        digiRadar.SelectedArea = "Canyon";
        digiRadar.SelectedScreen.ShouldBe(digiRadar.Screens[0]);
        versions.Items.Count.ShouldBe(0);

        digiRadar.SelectedArea = "Forest";
        digiRadar.SelectedScreen.ShouldBe(digiRadar.Screens[0]);
        versions.SelectedItem.ShouldBe(digiRadar.SelectedScreen);
        view.UpdateLayout();
        ((ListBoxItem)versions.ItemContainerGenerator.ContainerFromIndex(0)).IsSelected.ShouldBeTrue();
    }

    [Test]
    public void OpenBottomPane_ShouldComeBackClosed_WhenItWasHidden()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        sut.ToggleBottomPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -12), "the pane is open");

        // Act & Assert
        sut.PaneEnabled = false;
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -525), "the pane is hidden");
        sut.PaneEnabled = true;
        UiThread.WaitUntil(() => IsAt(sut.PaneOffset, -475), "only the label is shown");
        sut.PaneIsOpen.ShouldBeFalse();
    }

    [Test]
    public void BottomPane_ShouldPushTheOtherLabelAway_WhenItComesIntoView()
    {
        // Arrange
        using FakeDisc disc = new();
        using DigiRadarViewModel digiRadar = new();
        digiRadar.OpenDisc(disc.Path);
        HistoricEvolutionsBottomPaneViewModelComponent first = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        AreaOverviewBottomPaneViewModelComponent second = Track(new AreaOverviewBottomPaneViewModelComponent { OtherPane = first });
        first.OtherPane = second;
        UiThread.WaitUntil(() => first.PaneIsClosed, "the first pane is closed");
        double furthestToTheLeft = 0;
        double furthestToTheRight = 0;
        first.PropertyChanged += (_, _) => furthestToTheLeft = Math.Min(furthestToTheLeft, first.LabelOffset);
        second.PropertyChanged += (_, _) => furthestToTheRight = Math.Max(furthestToTheRight, second.LabelOffset);

        // Act & Assert
        first.PaneEnabled = false;
        second.ShowPage(new DigiRadarUserControl { DataContext = digiRadar });
        UiThread.WaitUntil(() => first.PaneIsHidden && IsAt(second.LabelOffset, 0), "the second label took the place of the first one");
        (second.PaneOffset, second.LabelOpacity).ShouldBe((-second.PaneHeight, 1));
        (furthestToTheLeft, furthestToTheRight).ShouldBe((-215, 215));

        // Act & Assert: an open pane closes first, and only then the labels move. The two can start one frame apart, so a label can be a few pixels ahead.
        second.ToggleBottomPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(second.PaneOffset, -12), "the second pane is open");
        bool labelMovedTooEarly = false;
        second.PropertyChanged += (_, e) => labelMovedTooEarly |= e.PropertyName == nameof(second.PaneOffset) && second.PaneOffset > -second.PaneHeight + 1 && (second.LabelOffset > 10 || first.LabelOffset > -205);

        first.PaneEnabled = true;
        second.ShowPage(new UserControl());
        UiThread.WaitUntil(() => second.PaneIsHidden && IsAt(first.LabelOffset, 0), "the first label is back");
        (first.PaneOffset, first.LabelOpacity).ShouldBe((-475, 1));
        labelMovedTooEarly.ShouldBeFalse();
        second.LabelOffset.ShouldBe(0);
        furthestToTheRight.ShouldBe(215);
    }

    [Test]
    public void BottomPane_ShouldOnlySyncAutomatically_WhenConnectedInAutoMode()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        sut.EmulatorConnected = true;
        using IDisposable subscription = HistoricEvolutionEventHub.SyncAllStagesHistoricEvolutionsObservable.Subscribe(_ => _syncCount++);

        // Act & Assert
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UiThread.TryWaitUntil(() => _syncCount > 0, timeoutSeconds: 4).ShouldBeTrue();

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        _syncCount = 0;
        UiThread.TryWaitUntil(() => _syncCount > 0, timeoutSeconds: 3).ShouldBeFalse();
    }

    [Test]
    public void BottomPane_ShouldOnlySyncAutomatically_WhileTheEmulatorIsConnected()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        using IDisposable subscription = HistoricEvolutionEventHub.SyncAllStagesHistoricEvolutionsObservable.Subscribe(_ => _syncCount++);
        _syncCount = 0;

        // Act & Assert
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        sut.EmulatorConnected.ShouldBeTrue();
        UiThread.TryWaitUntil(() => _syncCount > 0, timeoutSeconds: 4).ShouldBeTrue();

        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        sut.EmulatorConnected.ShouldBeFalse();
        _syncCount = 0;
        UiThread.TryWaitUntil(() => _syncCount > 0, timeoutSeconds: 3).ShouldBeFalse();
    }

    [Test]
    public void Panes_ShouldTellTheViewEverything_WhenTheConnectionChanges()
    {
        // Arrange
        EmulatorLinkRightPaneViewModelComponent right = Track(new EmulatorLinkRightPaneViewModelComponent());
        HistoricEvolutionsBottomPaneViewModelComponent bottom = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        bottom.ToggleBottomPaneCommand.Execute(null);
        UiThread.WaitUntil(() => !bottom.PaneIsMoving, "the pane is open");
        (string, Action)[] changes =
        [
            ("connecting", () => EmulatorLinkEventHub.SignalEmulatorConnected(true)),
            ("choosing manual", () => UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual)),
            ("choosing auto", () => UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto)),
            ("disconnecting", () => EmulatorLinkEventHub.SignalEmulatorConnected(false))
        ];

        // Act & Assert
        foreach ((string name, Action change) in changes)
        {
            bottom.ShouldTellEveryChange(() => right.ShouldTellEveryChange(change, name), name);
        }
    }

    [Test]
    public void BottomPaneSyncButtons_ShouldWaitForThePane_WhenItOpens()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        sut.EmulatorButtonSectionOffset.ShouldBe(-65);
        double paneWhenTheButtonsCame = double.MinValue;
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(sut.EmulatorButtonSectionOffset) && paneWhenTheButtonsCame.Equals(double.MinValue))
            {
                paneWhenTheButtonsCame = sut.PaneOffset;
            }
        };

        // Act
        sut.ToggleBottomPaneCommand.Execute(null);
        UiThread.WaitUntil(() => IsAt(sut.EmulatorButtonSectionOffset, -12), "the buttons are shown");

        // Assert
        paneWhenTheButtonsCame.ShouldBeGreaterThan(-30);
    }

    [TestCase(true, -475)]
    [TestCase(false, -525)]
    public void BottomPane_ShouldStartInItsPlace_WhenTheStartPageUsesItOrNot(bool isEnabled, double offset)
    {
        // Act
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent(isEnabled));

        // Assert
        sut.PaneOffset.ShouldBe(offset);
        sut.PaneIsHidden.ShouldBe(!isEnabled);
    }

    [Test]
    public void BottomPane_ShouldMoveSmoothly_WhenItOpensAndCloses()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        UiThread.WaitUntil(() => sut is { PaneIsMoving: false, PaneIsClosed: true }, "the pane is closed");
        List<double> offsets = [];
        List<bool> takesSpace = [];
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(sut.PaneOffset))
            {
                offsets.Add(sut.PaneOffset);
                sut.PaneIsMoving.ShouldBeTrue();
                takesSpace.Add(!sut.PaneIsClosed);
            }
        };

        // Act & Assert
        sut.ShouldTellEveryChange(() => sut.ToggleBottomPaneCommand.Execute(null));
        sut.PaneIsMoving.ShouldBeTrue();
        sut.PaneIsClosed.ShouldBeFalse("the window must have room before the pane moves");
        UiThread.WaitUntil(() => !sut.PaneIsMoving, "the pane is open");
        offsets.Count.ShouldBeGreaterThan(5);
        offsets.ShouldBeInOrder();
        offsets.ShouldAllBe(offset => offset >= -475 && offset <= -12);
        takesSpace.ShouldAllBe(takes => takes);
        sut.PaneIsHidden.ShouldBeFalse();
        (sut.LabelOffset, sut.LabelOpacity).ShouldBe((0, 1));

        offsets.Clear();
        sut.ToggleBottomPaneCommand.Execute(null);
        sut.PaneIsClosed.ShouldBeFalse();
        UiThread.WaitUntil(() => !sut.PaneIsMoving, "the pane is closed");
        offsets.Count.ShouldBeGreaterThan(5);
        offsets.ShouldBeInOrder(SortDirection.Descending);
        sut.PaneOffset.ShouldBe(-475);
        sut.PaneIsClosed.ShouldBeTrue();
    }

    [Test]
    public void AreaOverview_ShouldHaveRoomForFivePictures()
    {
        // Act
        AreaOverviewBottomPaneViewModelComponent sut = Track(new AreaOverviewBottomPaneViewModelComponent());

        // Assert
        sut.PaneWidth.ShouldBe(Math.Max(sut.PaneHeight * 1.35 - 41, 780));
        sut.ClosedMargin.ShouldBe(new Thickness(0, 0, 0, -sut.PaneHeight));
        sut.PaneOffset.ShouldBe(-sut.PaneHeight - 50);
    }

    [Test]
    public void BottomPaneSyncButtons_ShouldOnlySyncTheirOwnStage_WhenPressed()
    {
        // Arrange
        HistoricEvolutionsBottomPaneViewModelComponent sut = Track(new HistoricEvolutionsBottomPaneViewModelComponent());
        List<string> syncs = [];
        (ICommand Command, IObservable<Unit> Signal, string Stage)[] buttons =
        [
            (sut.SignalSyncFreshStageHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncFreshStageHistoricEvolutionsObservable, "Fresh"),
            (sut.SignalSyncInTrainingStageHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncInTrainingStageHistoricEvolutionsObservable, "In-Training"),
            (sut.SignalSyncRookieStageHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncRookieStageHistoricEvolutionsObservable, "Rookie"),
            (sut.SignalSyncChampionStageHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncChampionStageHistoricEvolutionsObservable, "Champion"),
            (sut.SignalSyncUltimateStageHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncUltimateStageHistoricEvolutionsObservable, "Ultimate"),
            (sut.SignalSyncAllStagesHistoricEvolutionsCommand, HistoricEvolutionEventHub.SyncAllStagesHistoricEvolutionsObservable, "All")
        ];
        IDisposable[] subscriptions = buttons.Select(button => button.Signal.Subscribe(_ => syncs.Add(button.Stage))).ToArray();

        // Act
        foreach ((ICommand command, _, _) in buttons)
        {
            command.Execute(null);
        }

        // Assert
        syncs.ShouldBe(buttons.Select(button => button.Stage));

        foreach (IDisposable subscription in subscriptions)
        {
            subscription.Dispose();
        }
    }
}