namespace MemoryAccess.MemoryValues.World;

/// <summary>An item and the tile of the screen it lies on or can appear on.</summary>
/// <param name="Chance">From 0 to 1, that the item appears on this tile.</param>
public sealed record ItemSpot(Item Item, short TileX, short TileY, double Chance = 1);