using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// What decides which Digimon are on a screen.
/// </summary>
public sealed class ScreenDigimon(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    // The streets of File City and the buildings there.
    private const byte FIRST_CITY_SCREEN = 168;
    private const byte LAST_CITY_SCREEN = 218;
    private const byte GREEN_GYM = 112;
    private const byte ARENA_LOBBY = 223;

    private const byte HOUR_VARIABLE = 107;

    private readonly ScreenScripts _scripts = new(mem, ram);

    private ScreenDigimon() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ScreenDigimon Empty { get; } = new();

    /// <summary>When the player entered the screen. The game only places the Digimon at that moment.</summary>
    public int Hour { get; private set; }

    protected override void OnUpdateData()
    {
        _scripts.FollowPlaytime();

        if (GameState.IsInBattle(mem, ram) || !_scripts.HasNewScreen())
        {
            return;
        }

        Hour = _scripts.ReadVariable(HOUR_VARIABLE);

        EmulatorLinkEventHub.SignalScreenDigimonSynchronized();
    }

    internal static bool IsCity(byte screen) => screen is >= FIRST_CITY_SCREEN and <= LAST_CITY_SCREEN or GREEN_GYM or ARENA_LOBBY;

    public static List<DigimonSpawn> GetResidents(IEnumerable<DigimonSpawn> spawns, byte screen) => IsCity(screen)
        ? spawns.Where(spawn => !spawn.IsEnemy).ToList()
        : [];

    /// <summary>The game has more than one ID for some Digimon. Here every name is only once in the list.</summary>
    /// <param name="mem">Where the names are.</param>
    public static List<DigimonSpawn> CreateSpawns(ProcessMemory mem, PsxRam ram, IEnumerable<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns) =>
        spawns
            .Where(spawn => spawn.Digimon < DigimonNames.COUNT)
            .GroupBy(spawn => DigimonNames.Read(mem, ram, spawn.Digimon))
            .Select(group => new DigimonSpawn(group.Key, group.SelectMany(spawn => spawn.Hours).Distinct().Order().ToList(), Math.Min(1, group.Sum(spawn => spawn.Chance)), group.Any(spawn => spawn.IsEnemy)))
            .ToList();
}