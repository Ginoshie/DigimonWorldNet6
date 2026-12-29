using System.Text;
using MemoryAccess.Core;
using Shared.Enums;

namespace MemoryAccess.MemoryValues.Evolution;

/// <summary>
/// The evolution tables in the game program: which Digimon can evolve into which, and what that requires.
/// </summary>
public sealed class EvolutionData(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    public const int DIGIMON_COUNT = 66;

    // Vice and its patches put other Digimon in these places.
    public const int FIRST_CHANGED_DIGIMON = 62;
    public const int SECOND_CHANGED_DIGIMON = 63;

    // ===== Tables, all indexed by Digimon ID =====
    private const int NAMES_OFFSET = 0x0012CEB4;
    private const int NAMES_ENTRY_SIZE = 52;
    private const int NAME_LENGTH = 20;

    private const int REQUIREMENTS_OFFSET = 0x0012ABEC;
    private const int REQUIREMENTS_ENTRY_SIZE = 28;

    private const int PATHS_OFFSET = 0x0012B661;
    private const int PATHS_ENTRY_SIZE = 11;
    private const int PATHS_EVOLVES_INTO_INDEX = 5;
    private const byte NO_DIGIMON = 0xFF;

    private const int BATTLES_IS_MAXIMUM_FLAG = 1 << 0;
    private const int CARE_MISTAKES_IS_MAXIMUM_FLAG = 1 << 4;

    private EvolutionData() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static EvolutionData Empty { get; } = new();

    private byte[] Names { get; set; } = new byte[DIGIMON_COUNT * NAMES_ENTRY_SIZE];
    private byte[] Requirements { get; set; } = new byte[DIGIMON_COUNT * REQUIREMENTS_ENTRY_SIZE];
    private byte[] Paths { get; set; } = new byte[DIGIMON_COUNT * PATHS_ENTRY_SIZE];

    public string GetName(int digimonId) =>
        Encoding.ASCII.GetString(Names, digimonId * NAMES_ENTRY_SIZE, NAME_LENGTH).Split('\0')[0];

    /// <returns>The version of the game, recognized by the two Digimon that differ between all versions, or null when it is unknown or not loaded yet.</returns>
    public GameVariant? GetGameVariant() => GetGameVariant(GetName(FIRST_CHANGED_DIGIMON), GetName(SECOND_CHANGED_DIGIMON));

    /// <param name="firstName">The name of <see cref="FIRST_CHANGED_DIGIMON"/>.</param>
    /// <param name="secondName">The name of <see cref="SECOND_CHANGED_DIGIMON"/>.</param>
    public static GameVariant? GetGameVariant(string firstName, string secondName) => (firstName, secondName) switch
    {
        ("WereGarurumon", "Panjyamon") => GameVariant.Original,
        ("Machinedramon", "WereGarurumon") => GameVariant.Vice,
        ("Myotismon", "WereGarurumon") => GameVariant.Vice | GameVariant.MyotismonPatch,
        ("Machinedramon", "Panjyamon") => GameVariant.Vice | GameVariant.PanjyamonPatch,
        ("Myotismon", "Panjyamon") => GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch,
        _ => null
    };

    /// <returns>The Digimon IDs, in the order in which the game checks them.</returns>
    public int[] GetEvolutions(int digimonId) =>
        Paths.AsSpan(GetPathEntry(digimonId) * PATHS_ENTRY_SIZE, PATHS_ENTRY_SIZE)[PATHS_EVOLVES_INTO_INDEX..]
            .ToArray()
            .Where(id => id != NO_DIGIMON)
            .Select(id => (int)id)
            .ToArray();

    public EvolutionRequirement GetRequirement(int digimonId)
    {
        int entry = GetRequirementEntry(digimonId);
        byte[] requirements = Requirements;
        int flags = Read(13);

        return new EvolutionRequirement(
            PrecursorId: Read(0),
            Hp: Read(1) * 10,
            Mp: Read(2) * 10,
            Offense: Read(3),
            Defense: Read(4),
            Speed: Read(5),
            Brains: Read(6),
            CareMistakes: Read(7),
            IsCareMistakesAMaximum: (flags & CARE_MISTAKES_IS_MAXIMUM_FLAG) != 0,
            Weight: Read(8),
            Discipline: Read(9),
            Happiness: Read(10),
            Battles: Read(11),
            IsBattlesAMaximum: (flags & BATTLES_IS_MAXIMUM_FLAG) != 0,
            TechniqueCount: Read(12));

        int Read(int index) => BitConverter.ToInt16(requirements, entry * REQUIREMENTS_ENTRY_SIZE + index * sizeof(short));
    }

    /// <remarks>
    /// The table has no entries after ID 62. Vice evolves into the Digimon that come after it, and keeps their requirements in the unused entries of Fresh Digimon.
    /// The Panjyamon patch replaces WereGarurumon with Panjyamon, which shares the requirements of Leomon.
    /// The original game never evolves into them through this table.
    /// </remarks>
    private int GetRequirementEntry(int digimonId) => digimonId switch
    {
        63 => GetName(digimonId) == "Panjyamon" ? 48 : 1,
        64 => 15,
        65 => 29,
        _ => digimonId
    };

    /// <remarks>The paths end at ID 62 as well. That entry is unused by its own Digimon, an Ultimate, so the Panjyamon patch keeps Panjyamon's evolutions there.</remarks>
    private static int GetPathEntry(int digimonId) => digimonId == 63 ? 62 : digimonId;

    protected override void OnUpdateData()
    {
        Names = mem.ReadBytes(ram.A(NAMES_OFFSET), Names.Length);
        Requirements = mem.ReadBytes(ram.A(REQUIREMENTS_OFFSET), Requirements.Length);
        Paths = mem.ReadBytes(ram.A(PATHS_OFFSET), Paths.Length);
    }
}