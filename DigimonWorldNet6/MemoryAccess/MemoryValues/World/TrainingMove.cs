namespace MemoryAccess.MemoryValues.World;

/// <param name="Chance">The chance in percent to learn it. It can be 0, because the game has no chance for the first move of the first specialty.</param>
public sealed record TrainingMove(string Name, int Chance);