namespace MemoryAccess.MemoryValues.World;

/// <param name="Hours">The hours of the day, from 0 to 23, in which it is there when the player enters the screen. Empty for a resident of the city that is not recruited yet.</param>
/// <param name="Chance">The chance from 0 to 1 that it is there in those hours. When it differs per hour, the highest one.</param>
public sealed record DigimonSpawn(string Name, IReadOnlyList<int> Hours, double Chance, bool IsEnemy);