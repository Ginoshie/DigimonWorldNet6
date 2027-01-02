using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// What decides how much the partner gets from a training, as far as the other readers do not have it.
/// </summary>
public sealed class TrainingStats(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    private const int PARTNER_OFFSET = 0x001557A8;
    private const int BOOST_FLAGS_OFFSET = 0x001384AC;
    private const int BOOST_VALUE_OFFSET = 0x001384AE;

    private const int DIGIMON_OFFSET = 0x0012CEB4;
    private const int DIGIMON_ENTRY_SIZE = 52;
    private const int DIGIMON_LEVEL_INDEX = 29;

    private const int RAISING_OFFSET = 0x001225BC;
    private const int RAISING_ENTRY_SIZE = 28;
    private const int ENERGY_CAPACITY_INDEX = 8;
    private const int ENERGY_USAGE_INDEX = 10;
    private const int TRAINING_TYPE_INDEX = 20;

    // HP, MP, offense, defense, speed and brains. There is an unused counter between offense and defense.
    private static readonly int[] _stationOffsets = [0x001384C6, 0x001384C8, 0x001384CA, 0x001384CE, 0x001384D0, 0x001384D2];

    private TrainingStats() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static TrainingStats Empty { get; } = new();

    /// <summary>The ID of the partner. 0 when it is not there yet.</summary>
    public int Digimon { get; private set; }

    /// <summary>1 for a Fresh, up to 5 for an Ultimate.</summary>
    public int Level { get; private set; }

    public int TrainingType { get; private set; }

    public int EnergyCapacity { get; private set; }

    /// <summary>What the partner uses every hour.</summary>
    public int EnergyUsage { get; private set; }

    /// <summary>How often a Fresh or In-Training trained at each station: HP, MP, offense, defense, speed and brains.</summary>
    public IReadOnlyList<int> StationCounters { get; private set; } = [0, 0, 0, 0, 0, 0];

    /// <summary>One bit for every stat that food boosts for a while.</summary>
    public int BoostFlags { get; private set; }

    /// <summary>10 is normal.</summary>
    public int BoostValue { get; private set; }

    protected override void OnUpdateData()
    {
        int digimon = mem.ReadByte(ram.A(PARTNER_OFFSET));
        int raising = RAISING_OFFSET + digimon * RAISING_ENTRY_SIZE;

        Level = mem.ReadByte(ram.A(DIGIMON_OFFSET + digimon * DIGIMON_ENTRY_SIZE + DIGIMON_LEVEL_INDEX));
        EnergyCapacity = mem.ReadByte(ram.A(raising + ENERGY_CAPACITY_INDEX));
        EnergyUsage = mem.ReadByte(ram.A(raising + ENERGY_USAGE_INDEX));
        TrainingType = mem.ReadByte(ram.A(raising + TRAINING_TYPE_INDEX));
        StationCounters = _stationOffsets.Select(offset => (int)mem.ReadInt16(ram.A(offset))).ToList();
        BoostFlags = mem.ReadInt16(ram.A(BOOST_FLAGS_OFFSET));
        BoostValue = mem.ReadInt16(ram.A(BOOST_VALUE_OFFSET));
        Digimon = digimon;

        EmulatorLinkEventHub.SignalTrainingStatsSynchronized();
    }
}