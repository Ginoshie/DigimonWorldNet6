using MemoryAccess.MemoryValues.World;

namespace MemoryAccess.Disc;

/// <summary>A place on a screen where the script can put a Digimon.</summary>
/// <param name="Route">The points it keeps walking along, back to the first one after the last. Empty when it stays where it is.</param>
/// <param name="CircleRange">How far it goes from its place in every direction, when it keeps walking in circles there. Otherwise 0.</param>
/// <param name="Moves">The numbers of the animations of its moves.</param>
public sealed record DigimonPlace(short Digimon, int X, int Z, IReadOnlyList<(int X, int Z)> Route, int CircleRange, ChargeArea ChargeArea, IReadOnlyList<byte> Moves);