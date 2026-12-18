using System.Reactive;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;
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
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void LeftPane_ShouldSlideOpenAndClosed_WhenToggled()
    {
        // Arrange
        using NavigationLeftPaneViewModelComponent sut = new(_ => { });
        sut.PaneOffset.ShouldBe(120);

        // Act & Assert
        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => sut.PaneOffset == 12, "the pane is open");

        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => sut.PaneOffset == 120, "the pane is closed");
    }

    [Test]
    public void LeftPane_ShouldMoveSmoothlyBack_WhenClosedWhileStillOpening()
    {
        // Arrange
        using NavigationLeftPaneViewModelComponent sut = new(_ => { });
        sut.ToggleLeftPaneCommand.Execute(null);
        UiThread.WaitUntil(() => sut.PaneOffset < 90, "the pane is opening");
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
        UiThread.WaitUntil(() => sut.PaneOffset == 120, "the pane is closed");

        // Assert
        offsets.ShouldBeInOrder();
    }

    [Test]
    public void LeftPane_ShouldShowItsViewAndReuseIt_WhenNavigating()
    {
        // Arrange
        UserControl? shown = null;
        using NavigationLeftPaneViewModelComponent sut = new(view => shown = view);
        (ICommand Command, string View)[] navigation =
        [
            (sut.ShowDigiWikiCommand, "DigiWikiUserControl"),
            (sut.ShowTamerVisionCommand, "TamerVisionUserControl"),
            (sut.ShowEvoTreeHelperCommand, "EvoTreeHelperUserControl"),
            (sut.ShowCheatSheetCommand, "CheatSheetUserControl"),
            (sut.ShowEvolutionCalculatorCommand, "EvolutionCalculatorUserControl")
        ];

        foreach ((ICommand command, string view) in navigation)
        {
            // Act
            command.Execute(null);
            UserControl? first = shown;
            command.Execute(null);

            // Assert
            shown!.GetType().Name.ShouldBe(view);
            shown.ShouldBeSameAs(first);
        }

        shown.ShouldBeSameAs(sut.InitialContent);

        foreach (ICommand command in navigation.Select(item => item.Command))
        {
            command.Execute(null);
            (shown!.DataContext as IDisposable)?.Dispose();
        }
    }

    [Test]
    public void RightPane_ShouldOnlyBeAvailable_WhenConnectedInManualMode()
    {
        // Arrange
        using EmulatorLinkRightPaneViewModelComponent sut = new();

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
        UiThread.WaitUntil(() => sut.PaneOffset == -420, "the closed pane is shown");

        sut.ToggleRightPaneCommand.Execute(null);
        UiThread.WaitUntil(() => sut.PaneOffset == -12, "the pane is open");
    }

    [Test]
    public void RightPane_ShouldSlideIntoView_WhenEmulatorConnectsOnBackgroundThread()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        using EmulatorLinkRightPaneViewModelComponent sut = new();

        // Act
        Task.Run(() => sut.EmulatorConnected = true).GetAwaiter().GetResult();

        // Assert
        UiThread.WaitUntil(() => sut.PaneOffset == -420, "the closed pane is shown");
    }

    [Test]
    public void BottomPane_ShouldOnlyShowSyncButtons_WhenOpenAndConnectedInManualMode()
    {
        // Arrange
        using HistoricEvolutionsBottomPaneViewModelComponent sut = new();

        // Act & Assert
        sut.ToggleBottomPaneCommand.Execute(null);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();

        sut.EmulatorConnected = true;
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeTrue();
        UiThread.WaitUntil(() => sut.PaneOffset == -12 && sut.EmulatorButtonSectionOffset == -12, "the pane and the buttons are shown");

        sut.ToggleBottomPaneCommand.Execute(null);
        sut.EmulatorSyncButtonSectionIsOpen.ShouldBeFalse();
        UiThread.WaitUntil(() => sut.PaneOffset == -475, "the pane is closed");
    }

    [Test]
    public void BottomPane_ShouldOnlySyncAutomatically_WhenConnectedInAutoMode()
    {
        // Arrange
        using HistoricEvolutionsBottomPaneViewModelComponent sut = new() { EmulatorConnected = true };
        int syncs = 0;
        using IDisposable subscription = HistoricEvolutionEventHub.SyncAllStagesHistoricEvolutionsObservable.Subscribe(_ => syncs++);

        // Act & Assert
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UiThread.TryWaitUntil(() => syncs > 0, timeoutSeconds: 4).ShouldBeTrue();

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        syncs = 0;
        UiThread.TryWaitUntil(() => syncs > 0, timeoutSeconds: 3).ShouldBeFalse();
    }

    [Test]
    public void BottomPaneSyncButtons_ShouldOnlySyncTheirOwnStage_WhenPressed()
    {
        // Arrange
        using HistoricEvolutionsBottomPaneViewModelComponent sut = new();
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