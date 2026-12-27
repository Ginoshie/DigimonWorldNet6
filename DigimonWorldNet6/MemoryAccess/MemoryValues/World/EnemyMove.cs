namespace MemoryAccess.MemoryValues.World;

/// <param name="Digimon">Who uses it.</param>
/// <param name="Status">What the Digimon of the player can do with it.</param>
/// <param name="Chance">The chance in percent to learn it after a battle in which it is used. 0 when it cannot be learned, or is already known.</param>
public sealed record EnemyMove(string Digimon, string Name, MoveStatus Status, int Chance);