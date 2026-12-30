using DigimonWorld.Frontend.Common.ViewModelComponents;
using System;
using System.Diagnostics;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Frontend.WPF.Controls;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using ReactiveUI;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

public class HistoricEvolutionsBottomPaneViewModelComponent : BottomPaneBaseViewModel
{
    private const double PANE_HEIGHT = 475;
    private const double EMULATOR_SYNC_BUTTON_SECTION_OPENED_X_OFFSET = -12;
    private const double EMULATOR_SYNC_BUTTON_SECTION_CLOSED_X_OFFSET = -65;

    private readonly SynchronizationContext _uiSynchronizationContext;

    /// <param name="isEnabled">Whether the start page uses the pane.</param>
    public HistoricEvolutionsBottomPaneViewModelComponent(bool isEnabled = true) : base(isEnabled, PANE_HEIGHT, false)
    {
        _uiSynchronizationContext = SynchronizationContext.Current!;

        SignalSyncFreshStageHistoricEvolutionsCommand = new CommandHandler(SignalSyncFreshStageHistoricEvolutions);
        SignalSyncInTrainingStageHistoricEvolutionsCommand = new CommandHandler(SignalSyncInTrainingStageHistoricEvolutions);
        SignalSyncRookieStageHistoricEvolutionsCommand = new CommandHandler(SignalSyncRookieStageHistoricEvolutions);
        SignalSyncChampionStageHistoricEvolutionsCommand = new CommandHandler(SignalSyncChampionStageHistoricEvolutions);
        SignalSyncUltimateStageHistoricEvolutionsCommand = new CommandHandler(SignalSyncUltimateStageHistoricEvolutions);
        SignalSyncAllStagesHistoricEvolutionsCommand = new CommandHandler(SignalSyncAllStagesHistoricEvolutions);

        Disposables.Add(EmulatorLinkEventHub.EmulatorConnectedObservable.Subscribe(OnEmulatorConnectedChanged));
        Disposables.Add(EmulatorLinkEventHub.EmulatorLinkSyncModeChangedObservable.Subscribe(UpdateEmulatorLinkSyncMode));
        Disposables.Add(_memorySyncDisposable);

        EmulatorButtonSectionOffset = EmulatorSyncButtonSectionIsOpen ? EMULATOR_SYNC_BUTTON_SECTION_OPENED_X_OFFSET : EMULATOR_SYNC_BUTTON_SECTION_CLOSED_X_OFFSET;

        this.WhenAnyValue(x => x.EmulatorSyncButtonSectionIsOpen)
            .Select(emulatorSyncButtonSectionIsOpen => emulatorSyncButtonSectionIsOpen ? EMULATOR_SYNC_BUTTON_SECTION_OPENED_X_OFFSET : EMULATOR_SYNC_BUTTON_SECTION_CLOSED_X_OFFSET)
            .DistinctUntilChanged()
            .Select(targetOffset => AnimateOffset(EmulatorButtonSectionOffset, targetOffset, PaneEnabled ? ANIMATION_DURATION_IN_MS : SlidingPage.SlideDuration.TotalMilliseconds))
            .Switch()
            .Subscribe(v => EmulatorButtonSectionOffset = v)
            .DisposeWith(Disposables);

        EmulatorLinkSyncMode = UserConfigurationManager.EmulatorLinkConfig.EmulatorLinkSyncMode;
    }

    public ICommand SignalSyncFreshStageHistoricEvolutionsCommand { get; }

    public ICommand SignalSyncInTrainingStageHistoricEvolutionsCommand { get; }

    public ICommand SignalSyncRookieStageHistoricEvolutionsCommand { get; }

    public ICommand SignalSyncChampionStageHistoricEvolutionsCommand { get; }

    public ICommand SignalSyncUltimateStageHistoricEvolutionsCommand { get; }

    public ICommand SignalSyncAllStagesHistoricEvolutionsCommand { get; }

    public double EmulatorButtonSectionOffset
    {
        get;
        private set => SetField(ref field, value);
    }

    private async Task NotifyEmulatorSyncButtonSectionDelayedAsync()
    {
        await Task.Delay(ANIMATION_DURATION_IN_MS);
        OnPropertyChanged(nameof(EmulatorSyncButtonSectionIsOpen));
    }


    public bool EmulatorConnected
    {
        get;
        set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(EmulatorSyncButtonSectionIsOpen));
        }
    }

    public EmulatorLinkSyncMode EmulatorLinkSyncMode
    {
        get;
        set => SetField(ref field, value);
    }

    public bool EmulatorSyncButtonSectionIsOpen => PaneEnabled && PaneIsOpen && EmulatorConnected && EmulatorLinkSyncMode == EmulatorLinkSyncMode.Manual;

    protected override void OnPaneChanged()
    {
        if (PaneEnabled && PaneIsOpen)
        {
            _ = NotifyEmulatorSyncButtonSectionDelayedAsync();
        }
        else
        {
            OnPropertyChanged(nameof(EmulatorSyncButtonSectionIsOpen));
        }
    }

    private void SignalSyncFreshStageHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncFreshStageHistoricEvolutions();

    private void SignalSyncInTrainingStageHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncInTrainingStageHistoricEvolutions();

    private void SignalSyncRookieStageHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncRookieStageHistoricEvolutions();

    private void SignalSyncChampionStageHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncChampionStageHistoricEvolutions();

    private void SignalSyncUltimateStageHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncUltimateStageHistoricEvolutions();

    private void SignalSyncAllStagesHistoricEvolutions() => HistoricEvolutionEventHub.SignalSyncAllStagesHistoricEvolutions();

    private void OnEmulatorConnectedChanged(bool isConnected)
    {
        if (isConnected)
        {
            EmulatorConnected = true;

            if (EmulatorLinkSyncMode == EmulatorLinkSyncMode.Auto)
            {
                StartMemorySync();
            }
        }
        else
        {
            EmulatorConnected = false;

            StopMemorySync();
        }
    }

    private void UpdateEmulatorLinkSyncMode(EmulatorLinkSyncMode mode)
    {
        EmulatorLinkSyncMode = mode;

        OnPropertyChanged(nameof(EmulatorSyncButtonSectionIsOpen));

        switch (mode)
        {
            case EmulatorLinkSyncMode.Auto:
            {
                if (EmulatorConnected)
                {
                    StartMemorySync();
                }

                break;
            }
            case EmulatorLinkSyncMode.Manual:
                StopMemorySync();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private readonly SerialDisposable _memorySyncDisposable = new();

    private void StartMemorySync()
    {
        _memorySyncDisposable.Disposable = Observable
            .Interval(TimeSpan.FromSeconds(2))
            .ObserveOn(_uiSynchronizationContext)
            .TakeUntil(_ => !EmulatorConnected)
            .Subscribe(_ =>
            {
                if (!EmulatorConnected)
                {
                    return;
                }

                try
                {
                    SignalSyncAllStagesHistoricEvolutions();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error syncing historic evolutions: {ex}");
                }
            });
    }

    private void StopMemorySync() => _memorySyncDisposable.Disposable = null;
}