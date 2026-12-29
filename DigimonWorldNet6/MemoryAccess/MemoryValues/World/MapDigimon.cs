namespace MemoryAccess.MemoryValues.World;

/// <summary>A Digimon that is not the partner, and its position in the world of the game.</summary>
/// <param name="IsGone">Whether it is not there now, for example because it is defeated. Its position is then the place where the game puts it.</param>
public sealed record MapDigimon(string Name, int X, int Z, ChargeArea ChargeArea, bool IsGone = false);