using MemoryAccess.Core;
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

    private List<(byte Id, string Name, bool Fights)> _recruits = [];

    private ScreenDigimon() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ScreenDigimon Empty { get; } = new();

    public IReadOnlyList<DigimonSpawn> Spawns { get; private set; } = [];

    public IReadOnlyList<Recruit> Recruits { get; private set; } = [];

    /// <summary>The Digimon that can be on this screen of the city, also the ones that first have to be recruited. Empty outside the city.</summary>
    public IReadOnlyList<DigimonSpawn> Residents { get; private set; } = [];

    /// <summary>The moves of everyone on the map, the ones that can be learned first.</summary>
    public IReadOnlyList<EnemyMove> Moves { get; private set; } = [];

    protected override void OnUpdateData()
    {
        if (GameState.IsInBattle(mem, ram))
        {
            return;
        }

        Func<int, bool> isTriggerSet = _scripts.ReadTriggers();
        bool hasNewScreen = _scripts.HasNewScreen();

        if (hasNewScreen)
        {
            byte screen = _scripts.Screen!.Value;
            DigimonSpawnScript digimonScript = new(_scripts.ReadDigimonScript(), isTriggerSet, _scripts.ReadVariables());
            Spawns = ReadSpawns(digimonScript, screen);
            Residents = screen is >= FIRST_CITY_SCREEN and <= LAST_CITY_SCREEN or GREEN_GYM or ARENA_LOBBY
                ? [.. Spawns.Where(spawn => !spawn.IsEnemy), .. ReadFutureResidents(digimonScript, screen, isTriggerSet)]
                : [];
            _recruits = new RecruitScript(_scripts.ReadScreenScript()).GetRecruits().Select(recruit => (recruit.Digimon, DigimonNames.Read(mem, ram, recruit.Digimon), recruit.Fights)).ToList();
        }

        List<Recruit> recruits = _recruits.Select(recruit => new Recruit(recruit.Name, isTriggerSet(RecruitScript.GetTrigger(recruit.Id)), recruit.Fights)).ToList();
        List<EnemyMove> moves = EnemyMoves.Read(mem, ram);

        if (!hasNewScreen && recruits.SequenceEqual(Recruits) && moves.SequenceEqual(Moves))
        {
            return;
        }

        Recruits = recruits;
        Moves = moves;

        EmulatorLinkEventHub.SignalScreenDigimonSynchronized();
    }

    // The game has more than one ID for some Digimon.
    private List<DigimonSpawn> ReadSpawns(DigimonSpawnScript digimonScript, byte screen) =>
        digimonScript.GetSpawns(screen)
            .Where(spawn => spawn.Digimon < DigimonNames.COUNT)
            .GroupBy(spawn => DigimonNames.Read(mem, ram, spawn.Digimon))
            .Select(group => new DigimonSpawn(group.Key, group.SelectMany(spawn => spawn.Hours).Distinct().Order().ToList(), Math.Min(1, group.Sum(spawn => spawn.Chance)), group.Any(spawn => spawn.IsEnemy)))
            .ToList();

    private IEnumerable<DigimonSpawn> ReadFutureResidents(DigimonSpawnScript digimonScript, byte screen, Func<int, bool> isTriggerSet)
    {
        HashSet<string> notRecruited = RecruitScript.Recruitable
            .Where(digimon => !isTriggerSet(RecruitScript.GetTrigger(digimon)))
            .Select(digimon => DigimonNames.Read(mem, ram, digimon))
            .ToHashSet();

        return digimonScript.GetFriendlyDigimon(screen)
            .Where(digimon => digimon < DigimonNames.COUNT)
            .Select(digimon => DigimonNames.Read(mem, ram, digimon))
            .Distinct()
            .Where(name => notRecruited.Contains(name) && Spawns.All(spawn => spawn.Name != name))
            .Select(name => new DigimonSpawn(name, [], 0, false));
    }
}