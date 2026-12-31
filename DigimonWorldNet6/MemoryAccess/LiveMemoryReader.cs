using System.ComponentModel;
using System.Reactive.Disposables;
using MemoryAccess.Core;
using MemoryAccess.MemoryValues.Digimon;
using MemoryAccess.MemoryValues.Evolution;
using MemoryAccess.MemoryValues.Tamer;
using MemoryAccess.MemoryValues.Technical;
using MemoryAccess.MemoryValues.World;
using Shared.Services;
using Shared.Services.Events;

namespace MemoryAccess;

public sealed class LiveMemoryReader : INotifyPropertyChanged, IDisposable
{
    // Agumon's name in the Digimon table of the US game program. Unlike the stats, it is there before a save is loaded.
    private const int AGUMON_NAME_OFFSET = 0x0012CF50;
    // The program takes a few seconds to load from disc, so one missing name does not mean a wrong ROM yet.
    private const int FAILED_ROM_CHECKS_BEFORE_REPORT = 5;

    private static readonly Lazy<LiveMemoryReader> _instance = new(() => new LiveMemoryReader());

    private readonly CompositeDisposable _disposables;

    private CancellationTokenSource? _cts;
    private ProcessMemory _emulator = ProcessMemory.Empty;

    private readonly SerialDisposable _parameterStats = new();
    private readonly SerialDisposable _conditionStats = new();
    private readonly SerialDisposable _profileStats = new();
    private readonly SerialDisposable _combatStats = new();
    private readonly SerialDisposable _inventoryStats = new();
    private readonly SerialDisposable _careStats = new();
    private readonly SerialDisposable _techniqueStats = new();
    private readonly SerialDisposable _historicEvolutions = new();
    private readonly SerialDisposable _worldTime = new();
    private readonly SerialDisposable _recruitment = new();
    private readonly SerialDisposable _tamer = new();
    private readonly SerialDisposable _technical = new();
    private readonly SerialDisposable _evolutionData = new();
    private readonly SerialDisposable _itemSpawns = new();
    private readonly SerialDisposable _screenMap = new();
    private readonly SerialDisposable _screenDigimon = new();
    private readonly SerialDisposable _gameProgress = new();

    public static LiveMemoryReader Instance => _instance.Value;

    private LiveMemoryReader()
    {
        _disposables = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorProcessNameChangedObservable.Subscribe(OnEmulatorProcessNameChanged),
            EmulatorLinkEventHub.EmulatorReconnectRequestedObservable.Subscribe(_ => Start())
        );

        _parameterStats.Disposable = ParameterStats.Empty;
        _conditionStats.Disposable = ConditionStats.Empty;
        _profileStats.Disposable = ProfileStats.Empty;
        _combatStats.Disposable = CombatStats.Empty;
        _inventoryStats.Disposable = InventoryStats.Empty;
        _careStats.Disposable = CareStats.Empty;
        _techniqueStats.Disposable = TechniqueStats.Empty;
        _historicEvolutions.Disposable = HistoricEvolutions.Empty;
        _worldTime.Disposable = WorldTime.Empty;
        _recruitment.Disposable = Recruitment.Empty;
        _tamer.Disposable = Tamer.Empty;
        _technical.Disposable = Technical.Empty;
        _evolutionData.Disposable = EvolutionData.Empty;
        _itemSpawns.Disposable = ItemSpawns.Empty;
        _screenMap.Disposable = ScreenMap.Empty;
        _screenDigimon.Disposable = ScreenDigimon.Empty;
        _gameProgress.Disposable = GameProgress.Empty;
    }

    /// <summary>Where the memory of the game comes from. Set it before <see cref="Start"/>.</summary>
    public EmulatorSource Source { get; set; } = new WindowsEmulatorSource(UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName);

    public ParameterStats ParameterStats
    {
        get => (ParameterStats)_parameterStats.Disposable!;
        private set => _parameterStats.Disposable = value;
    }

    public ConditionStats ConditionStats
    {
        get => (ConditionStats)_conditionStats.Disposable!;
        private set => _conditionStats.Disposable = value;
    }

    public ProfileStats ProfileStats
    {
        get => (ProfileStats)_profileStats.Disposable!;
        private set => _profileStats.Disposable = value;
    }

    public CombatStats CombatStats
    {
        get => (CombatStats)_combatStats.Disposable!;
        private set => _combatStats.Disposable = value;
    }

    public InventoryStats InventoryStats
    {
        get => (InventoryStats)_inventoryStats.Disposable!;
        private set => _inventoryStats.Disposable = value;
    }

    public CareStats CareStats
    {
        get => (CareStats)_careStats.Disposable!;
        private set => _careStats.Disposable = value;
    }

    public TechniqueStats TechniqueStats
    {
        get => (TechniqueStats)_techniqueStats.Disposable!;
        private set => _techniqueStats.Disposable = value;
    }

    public HistoricEvolutions HistoricEvolutions
    {
        get => (HistoricEvolutions)_historicEvolutions.Disposable!;
        private set => _historicEvolutions.Disposable = value;
    }

    public WorldTime WorldTime
    {
        get => (WorldTime)_worldTime.Disposable!;
        private set => _worldTime.Disposable = value;
    }

    public Recruitment Recruitment
    {
        get => (Recruitment)_recruitment.Disposable!;
        private set => _recruitment.Disposable = value;
    }

    public Tamer Tamer
    {
        get => (Tamer)_tamer.Disposable!;
        private set => _tamer.Disposable = value;
    }

    public Technical Technical
    {
        get => (Technical)_technical.Disposable!;
        private set => _technical.Disposable = value;
    }

    public EvolutionData EvolutionData
    {
        get => (EvolutionData)_evolutionData.Disposable!;
        private set => _evolutionData.Disposable = value;
    }

    public ItemSpawns ItemSpawns
    {
        get => (ItemSpawns)_itemSpawns.Disposable!;
        private set => _itemSpawns.Disposable = value;
    }

    public ScreenMap ScreenMap
    {
        get => (ScreenMap)_screenMap.Disposable!;
        private set => _screenMap.Disposable = value;
    }

    public ScreenDigimon ScreenDigimon
    {
        get => (ScreenDigimon)_screenDigimon.Disposable!;
        private set => _screenDigimon.Disposable = value;
    }

    public GameProgress GameProgress
    {
        get => (GameProgress)_gameProgress.Disposable!;
        private set => _gameProgress.Disposable = value;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool Connected
    {
        get;
        private set
        {
            if (field == value)
            {
                return;
            }

            field = value;

            EmulatorLinkEventHub.SignalEmulatorConnected(field);

            OnPropertyChanged(nameof(Connected));
        }
    }

    /// <returns>The paths of the files that the emulator has open, like the disc image of the game. Empty without a connection.</returns>
    public IReadOnlyList<string> FindOpenFiles() => Connected && Source is WindowsEmulatorSource && _emulator != ProcessMemory.Empty ? OpenFiles.Find(_emulator.Handle) : [];

    public void Start()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        Task.Run(() => MonitorEmulatorAsync(_cts.Token));
    }

    private void OnEmulatorProcessNameChanged(string emulatorProcessName)
    {
        if (Source is not WindowsEmulatorSource source || source.ProcessName == emulatorProcessName)
        {
            return;
        }

        Source = new WindowsEmulatorSource(emulatorProcessName);

        Start();
    }

    private async Task MonitorEmulatorAsync(CancellationToken token)
    {
        object? attachedEmulator = null;
        bool isUsRom = false;
        int failedRomChecks = 0;

        Connected = false;
        EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);

        while (!token.IsCancellationRequested)
        {
            try
            {
                object? emulator = Source.Find();

                if (emulator == null)
                {
                    if (Connected)
                    {
                        Connected = false;
                        ResetMemorySyncs();
                        attachedEmulator = null;
                    }

                    failedRomChecks = 0;
                    EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);

                    await Task.Delay(1000, token);
                    continue;
                }

                if (!emulator.Equals(attachedEmulator))
                {
                    isUsRom = Attach(emulator);
                    attachedEmulator = emulator;
                }

                // Before connecting, because consumers look up the Digimon of this version as soon as they are told about the connection.
                UpdateGameVariant();

                if (AreParameterStatsWithinExpectedRanges())
                {
                    Connected = true;
                    failedRomChecks = 0;
                    EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);
                } else
                {
                    // Keep trying: the stats are 0 until a save is loaded.
                    Connected = false;
                    ResetMemorySyncs();
                    attachedEmulator = null;

                    failedRomChecks = isUsRom ? 0 : failedRomChecks + 1;
                    EmulatorLinkEventHub.SignalEmulatorWaitsForSave(isUsRom);

                    if (failedRomChecks == FAILED_ROM_CHECKS_BEFORE_REPORT)
                    {
                        EmulatorLinkEventHub.SignalEmulatorInvalidRomDetected();
                    }
                }

                await Task.Delay(1000, token);
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                Connected = false;
                await Task.Delay(1000, token);
            }
        }
    }

    /// <returns>Whether the US version of the game is loaded.</returns>
    private bool Attach(object emulator)
    {
        (ProcessMemory mem, PsxRam ram) = Source.Open(emulator);
        _emulator = mem;

        ParameterStats = new ParameterStats(mem, ram);
        ParameterStats.UpdateData();
        ConditionStats = new ConditionStats(mem, ram);
        ConditionStats.UpdateData();
        ProfileStats = new ProfileStats(mem, ram);
        ProfileStats.UpdateData();
        CombatStats = new CombatStats(mem, ram);
        CombatStats.UpdateData();
        InventoryStats = new InventoryStats(mem, ram);
        InventoryStats.UpdateData();
        CareStats = new CareStats(mem, ram);
        CareStats.UpdateData();
        TechniqueStats = new TechniqueStats(mem, ram);
        TechniqueStats.UpdateData();
        HistoricEvolutions = new HistoricEvolutions(mem, ram);
        HistoricEvolutions.UpdateData();
        Recruitment = new Recruitment(mem, ram);
        Recruitment.UpdateData();
        Tamer = new Tamer(mem, ram);
        Tamer.UpdateData();
        Technical = new Technical(mem, ram);
        Technical.UpdateData();
        EvolutionData = new EvolutionData(mem, ram);
        EvolutionData.UpdateData();
        ItemSpawns = new ItemSpawns(mem, ram);
        ItemSpawns.UpdateData();
        ScreenMap = new ScreenMap(mem, ram);
        ScreenMap.UpdateData();
        ScreenDigimon = new ScreenDigimon(mem, ram);
        ScreenDigimon.UpdateData();
        GameProgress = new GameProgress(mem, ram);
        GameProgress.UpdateData();

        try
        {
            WorldTime = new WorldTime(mem, ram);
            WorldTime.UpdateData();
        }
        catch
        {
            WorldTime = WorldTime.Empty;
        }

        return mem.ReadBytes(ram.A(AGUMON_NAME_OFFSET), 7).AsSpan().SequenceEqual("Agumon\0"u8);
    }

    /// <remarks>Does nothing when the version is chosen by hand. Saved right away, so the last played version is still used without a connection.</remarks>
    private void UpdateGameVariant()
    {
        if (!UserConfigurationManager.EvolutionCalculatorConfig.AutoDetectGameVariant || EvolutionData.GetGameVariant() is not { } gameVariant || gameVariant == UserConfigurationManager.EvolutionCalculatorConfig.GameVariant)
        {
            return;
        }

        UserConfigurationManager.SetEvolutionCalculatorMode(gameVariant);
        UserConfigurationManager.SaveConfiguration();
    }

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private bool AreParameterStatsWithinExpectedRanges()
    {
        short hp = ParameterStats.Hp;
        short mp = ParameterStats.Mp;
        short off = ParameterStats.Offense;
        short def = ParameterStats.Defense;
        short spd = ParameterStats.Speed;
        short brn = ParameterStats.Brains;

        return hp is >= 1 and <= 9999
               && mp is >= 1 and <= 9999
               && off is >= 1 and <= 999
               && def is >= 1 and <= 999
               && spd is >= 1 and <= 999
               && brn is >= 1 and <= 999;
    }

    private void ResetMemorySyncs()
    {
        _emulator = ProcessMemory.Empty;
        ParameterStats = ParameterStats.Empty;
        ConditionStats = ConditionStats.Empty;
        ProfileStats = ProfileStats.Empty;
        CombatStats = CombatStats.Empty;
        InventoryStats = InventoryStats.Empty;
        CareStats = CareStats.Empty;
        TechniqueStats = TechniqueStats.Empty;
        HistoricEvolutions = HistoricEvolutions.Empty;
        WorldTime = WorldTime.Empty;
        Recruitment = Recruitment.Empty;
        Tamer = Tamer.Empty;
        Technical = Technical.Empty;
        EvolutionData = EvolutionData.Empty;
        ItemSpawns = ItemSpawns.Empty;
        ScreenMap = ScreenMap.Empty;
        ScreenDigimon = ScreenDigimon.Empty;
        GameProgress = GameProgress.Empty;
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _cts?.Cancel();
        _cts?.Dispose();
    }
}