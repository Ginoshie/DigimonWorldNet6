namespace MemoryAccess.MemoryValues.World;

/// <param name="Chance">From 0 to 1, that it appears at least once when the player enters the screen.</param>
public sealed record PossibleItem(Item Item, double Chance);