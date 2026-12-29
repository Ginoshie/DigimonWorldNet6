using MemoryAccess.Core;
using MemoryAccess.Disc;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The Digimon that can be on the screen the player is on, and the ones that can be recruited there.
/// </summary>
public sealed class ScreenDigimon(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    // The streets of File City and the buildings there.
    private const byte FIRST_CITY_SCREEN = 168;
    private const byte LAST_CITY_SCREEN = 218;
    private const byte GREEN_GYM = 112;
    private const byte ARENA_LOBBY = 223;

    private readonly ScreenScripts _scripts = new(mem, ram);

    private List<(byte Id, string Name, bool Fights, bool IsAvailable)> _recruits = [];

    private ScreenDigimon() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ScreenDigimon Empty { get; } = new();


    /// <summary>When the player entered the screen. The game only places the Digimon at that moment.</summary>
    public int Hour { get; private set; }

    public IReadOnlyList<DigimonSpawn> Spawns { get; private set; } = [];

    public IReadOnlyList<Recruit> Recruits { get; private set; } = [];

    /// <summary>The friendly Digimon that can be on this screen of the city. Empty outside the city.</summary>
    public IReadOnlyList<DigimonSpawn> Residents { get; private set; } = [];

    /// <summary>The moves of everyone on the map, the ones that can be learned first.</summary>
    public IReadOnlyList<EnemyMove> Moves { get; private set; } = [];

    protected override void OnUpdateData()
    {
        _scripts.FollowPlaytime();

        if (GameState.IsInBattle(mem, ram))
        {
            return;
        }

        Func<int, bool> isTriggerSet = _scripts.ReadTriggers();
        bool hasNewScreen = _scripts.HasNewScreen();

        if (hasNewScreen)
        {
            byte screen = _scripts.Screen!.Value;
            Func<byte, byte> readVariable = _scripts.ReadVariables();

            Hour = readVariable(DigimonSpawnScript.HOUR_VARIABLE);
            GameScript digimonScript = _scripts.ReadDigimonScript();
            GameScript screenScript = _scripts.ReadScreenScript();
            Spawns = ReadSpawns(mem, ram, new DigimonSpawnScript(digimonScript, isTriggerSet, readVariable), screen);
            Residents = GetResidents(Spawns, screen);
            _recruits = new RecruitScript(screenScript).GetRecruits()
                .Select(recruit => (recruit.Digimon, Name: DigimonNames.Read(mem, ram, recruit.Digimon), recruit.Fights))
                .Select(recruit => (recruit.Digimon, recruit.Name, recruit.Fights, PossibleSpawns.IsAvailable(digimonScript, screenScript, screen, isTriggerSet, id => id < DigimonNames.COUNT && DigimonNames.Read(mem, ram, id) == recruit.Name)))
                .ToList();
        }

        List<Recruit> recruits = _recruits.Select(recruit => new Recruit(recruit.Name, isTriggerSet(RecruitScript.GetTrigger(recruit.Id)), recruit.Fights, recruit.IsAvailable)).ToList();
        List<EnemyMove> moves = EnemyMoves.Read(mem, ram);

        if (!hasNewScreen && recruits.SequenceEqual(Recruits) && moves.SequenceEqual(Moves))
        {
            return;
        }

        Recruits = recruits;
        Moves = moves;

        EmulatorLinkEventHub.SignalScreenDigimonSynchronized();
    }

    internal static bool IsCity(byte screen) => screen is >= FIRST_CITY_SCREEN and <= LAST_CITY_SCREEN or GREEN_GYM or ARENA_LOBBY;

    internal static List<DigimonSpawn> GetResidents(IEnumerable<DigimonSpawn> spawns, byte screen) => IsCity(screen)
        ? spawns.Where(spawn => !spawn.IsEnemy).ToList()
        : [];

    private static List<DigimonSpawn> ReadSpawns(ProcessMemory mem, PsxRam ram, DigimonSpawnScript digimonScript, byte screen) =>
        CreateSpawns(mem, ram, digimonScript.GetSpawns(screen));

    /// <summary>The game has more than one ID for some Digimon. Here every name is only once in the list.</summary>
    /// <param name="mem">Where the names are.</param>
    internal static List<DigimonSpawn> CreateSpawns(ProcessMemory mem, PsxRam ram, IEnumerable<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns) =>
        spawns
            .Where(spawn => spawn.Digimon < DigimonNames.COUNT)
            .GroupBy(spawn => DigimonNames.Read(mem, ram, spawn.Digimon))
            .Select(group => new DigimonSpawn(group.Key, group.SelectMany(spawn => spawn.Hours).Distinct().Order().ToList(), Math.Min(1, group.Sum(spawn => spawn.Chance)), group.Any(spawn => spawn.IsEnemy)))
            .ToList();
}