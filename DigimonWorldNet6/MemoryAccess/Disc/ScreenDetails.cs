using MemoryAccess.MemoryValues.World;

namespace MemoryAccess.Disc;

/// <summary>Everything that can be found on a screen, whatever the player has done.</summary>
/// <param name="Picture">Without the player and the Digimon, because nobody is there.</param>
/// <param name="Digimon">Every Digimon with its place, so one that has several places is in it more than once.</param>
/// <param name="OtherRecruits">Recruits that get their place in another way than by the script of the Digimon.</param>
public sealed record ScreenDetails(
    ScreenPicture Picture,
    ScreenItems Items,
    IReadOnlyList<DigimonSpawn> Spawns,
    IReadOnlyList<DigimonSpawn> Residents,
    IReadOnlyList<Recruit> Recruits,
    IReadOnlyList<EnemyMove> Moves,
    IReadOnlyList<PlacedDigimon> Digimon,
    IReadOnlyList<(string Name, DigimonPlace Place)> OtherRecruits);