using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Shared.Enums;

namespace Shared.Services.Events;

public static class EmulatorLinkEventHub
{
    private static readonly BehaviorSubject<bool> _emulatorConnectedSubject = new(false);
    private static readonly BehaviorSubject<bool> _emulatorWaitsForSaveSubject = new(false);
    private static readonly Subject<EmulatorLinkSyncMode> _emulatorSyncModeChangedSubject = new();
    private static readonly Subject<string> _emulatorProcessNameChangedSubject = new();
    private static readonly Subject<Unit> _recruitmentSynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonConditionStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonParameterStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonProfileStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonCombatStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _inventorySynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonCareStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _digimonTechniqueStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _historicEvolutionsSynchronizedSubject = new();
    private static readonly Subject<Unit> _itemSpawnsSynchronizedSubject = new();
    private static readonly Subject<Unit> _screenMapSynchronizedSubject = new();
    private static readonly Subject<Unit> _screenDigimonSynchronizedSubject = new();
    private static readonly Subject<Unit> _gameProgressSynchronizedSubject = new();
    private static readonly Subject<Unit> _trainingStatsSynchronizedSubject = new();
    private static readonly Subject<Unit> _emulatorInvalidRomDetectedSubject = new();
    private static readonly Subject<Unit> _emulatorReconnectRequestedSubject = new();

    public static IObservable<bool> EmulatorConnectedObservable => _emulatorConnectedSubject.AsObservable();
    /// <summary>Whether the right game is running, but no save is loaded yet, so there is no connection.</summary>
    public static IObservable<bool> EmulatorWaitsForSaveObservable => _emulatorWaitsForSaveSubject.AsObservable();
    public static IObservable<EmulatorLinkSyncMode> EmulatorLinkSyncModeChangedObservable => _emulatorSyncModeChangedSubject.AsObservable();
    public static IObservable<string> EmulatorProcessNameChangedObservable => _emulatorProcessNameChangedSubject.AsObservable();
    public static IObservable<Unit> RecruitmentSynchronizedObservable => _recruitmentSynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonConditionStatsSynchronizedObservable => _digimonConditionStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonParameterStatsSynchronizedObservable => _digimonParameterStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonProfileStatsSynchronizedObservable => _digimonProfileStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonCombatStatsSynchronizedObservable => _digimonCombatStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> InventorySynchronizedObservable => _inventorySynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonCareStatsSynchronizedObservable => _digimonCareStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> DigimonTechniqueStatsSynchronizedObservable => _digimonTechniqueStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> HistoricEvolutionsSynchronizedObservable => _historicEvolutionsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> ItemSpawnsSynchronizedObservable => _itemSpawnsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> ScreenMapSynchronizedObservable => _screenMapSynchronizedSubject.AsObservable();
    public static IObservable<Unit> ScreenDigimonSynchronizedObservable => _screenDigimonSynchronizedSubject.AsObservable();
    public static IObservable<Unit> GameProgressSynchronizedObservable => _gameProgressSynchronizedSubject.AsObservable();

    public static IObservable<Unit> TrainingStatsSynchronizedObservable => _trainingStatsSynchronizedSubject.AsObservable();
    public static IObservable<Unit> EmulatorInvalidRomDetectedObservable => _emulatorInvalidRomDetectedSubject.AsObservable();
    public static IObservable<Unit> EmulatorReconnectRequestedObservable => _emulatorReconnectRequestedSubject.AsObservable();

    public static void SignalEmulatorConnected(bool isConnected) => _emulatorConnectedSubject.OnNext(isConnected);
    public static void SignalEmulatorWaitsForSave(bool isWaiting) => _emulatorWaitsForSaveSubject.OnNext(isWaiting);
    public static void SignalEmulatorLinkSyncModeChanged(EmulatorLinkSyncMode mode) => _emulatorSyncModeChangedSubject.OnNext(mode);
    public static void SignalEmulatorProcessNameChanged(string processName) => _emulatorProcessNameChangedSubject.OnNext(processName);
    public static void SignalRecruitmentSynchronized() => _recruitmentSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonConditionStatsSynchronized() => _digimonConditionStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonParameterStatsSynchronized() => _digimonParameterStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonProfileStatsSynchronized() => _digimonProfileStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonCombatStatsSynchronized() => _digimonCombatStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalInventorySynchronized() => _inventorySynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonCareStatsSynchronized() => _digimonCareStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalDigimonTechniqueStatsSynchronized() => _digimonTechniqueStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalHistoricEvolutionsSynchronized() => _historicEvolutionsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalItemSpawnsSynchronized() => _itemSpawnsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalScreenMapSynchronized() => _screenMapSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalScreenDigimonSynchronized() => _screenDigimonSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalGameProgressSynchronized() => _gameProgressSynchronizedSubject.OnNext(Unit.Default);

    public static void SignalTrainingStatsSynchronized() => _trainingStatsSynchronizedSubject.OnNext(Unit.Default);
    public static void SignalEmulatorInvalidRomDetected() => _emulatorInvalidRomDetectedSubject.OnNext(Unit.Default);
    public static void SignalEmulatorReconnectRequested() => _emulatorReconnectRequestedSubject.OnNext(Unit.Default);
}