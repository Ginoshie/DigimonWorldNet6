namespace MemoryAccess.Disc;

/// <summary>A Digimon that the script can put on a screen.</summary>
/// <param name="Chances">From 0 to 1, for every hour of the day.</param>
/// <param name="IsAvailable">For every hour of the day. False when the script does not put it there, with what the player has done until now.</param>
public sealed record PlacedDigimon(string Name, DigimonPlace Place, IReadOnlyList<double> Chances, IReadOnlyList<bool> IsAvailable);