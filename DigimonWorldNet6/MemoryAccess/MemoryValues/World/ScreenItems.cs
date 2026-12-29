using System.Text;
using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

/// <summary>The items that can appear on a screen, and where.</summary>
/// <param name="Items">The most likely one first.</param>
/// <param name="Spots">Every spot where an item can appear, the most likely one first.</param>
public sealed record ScreenItems(IReadOnlyList<PossibleItem> Items, IReadOnlyList<ItemSpot> Spots)
{
    private const int ITEMS_OFFSET = 0x001269DC;
    private const int ITEMS_ENTRY_SIZE = 32;
    private const int ITEM_NAME_LENGTH = 20;

    public const int ITEM_COUNT = 128;

    public static ScreenItems Empty { get; } = new([], []);

    /// <param name="mem">Where the names of the items are.</param>
    public static ScreenItems Read(ProcessMemory mem, PsxRam ram, ItemSpawnScript script) => Read(mem, ram, script.GetSpawns(), script.GetChance);

    /// <param name="mem">Where the names of the items are.</param>
    /// <param name="getChance">The chance that an item is anywhere on the screen.</param>
    internal static ScreenItems Read(ProcessMemory mem, PsxRam ram, IEnumerable<(byte Item, double Chance, short TileX, short TileY)> spawns, Func<byte, double> getChance)
    {
        List<ItemSpot> spots = spawns
            .Where(spawn => spawn.Item < ITEM_COUNT && spawn.Chance > 0)
            .GroupBy(spawn => (spawn.Item, spawn.TileX, spawn.TileY))
            .Select(group => new ItemSpot(ReadItem(mem, ram, group.Key.Item), group.Key.TileX, group.Key.TileY, Math.Min(group.Sum(spawn => spawn.Chance), 1)))
            .OrderByDescending(spot => spot.Chance)
            .ToList();

        List<PossibleItem> items = spots
            .Select(spot => spot.Item)
            .Distinct()
            .Select(item => new PossibleItem(item, getChance(item.Id)))
            .OrderByDescending(item => item.Chance)
            .ToList();

        return new ScreenItems(items, spots);
    }

    public static Item ReadItem(ProcessMemory mem, PsxRam ram, byte id) =>
        new(id, Encoding.ASCII.GetString(mem.ReadBytes(ram.A(ITEMS_OFFSET + id * ITEMS_ENTRY_SIZE), ITEM_NAME_LENGTH)).Split('\0')[0].Trim());
}