namespace MemoryAccess.MemoryValues.World;

/// <summary>What decides which moves the Digimon of the player can learn.</summary>
/// <param name="LearnedMoves">One bit for every move.</param>
public sealed record Partner(byte Digimon, byte[] LearnedMoves);