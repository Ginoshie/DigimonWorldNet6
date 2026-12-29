namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// What the player has done. It never changes, because the game is read on another thread than the one that shows it.
/// </summary>
/// <param name="Partner">Null before the game is read.</param>
public sealed record Progress(Func<int, bool> IsTriggerSet, Partner? Partner);