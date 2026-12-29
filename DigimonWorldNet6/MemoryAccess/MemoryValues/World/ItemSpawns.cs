using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The items that lie on the screen the player is on.
/// </summary>
public sealed class ItemSpawns(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    // Every item on the ground has a slot. The game empties it when the item is picked up.
    private const int GROUND_ITEMS_OFFSET = 0x0013D4E8;
    private const int GROUND_ITEMS_ENTRY_SIZE = 16;
    private const int GROUND_ITEMS_COUNT = 11;
    private const int GROUND_ITEMS_TILE_X_INDEX = 4;
    private const int GROUND_ITEMS_TILE_Y_INDEX = 6;

    private readonly ScreenScripts _scripts = new(mem, ram);

    private ItemSpawns() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ItemSpawns Empty { get; } = new();

    /// <summary>The screen that the items belong to. Null until the first one is read.</summary>
    public byte? Screen { get; private set; }

    public IReadOnlyList<ItemSpot> ItemsOnScreen { get; private set; } = [];

    protected override void OnUpdateData()
    {
        _scripts.FollowPlaytime();

        if (GameState.IsInBattle(mem, ram))
        {
            return;
        }

        if (_scripts.HasNewScreen())
        {
            Screen = _scripts.Screen;

            EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
        }

        // While the game loads another screen, the items of the previous one stay.
        if (_scripts.Screen == Screen)
        {
            UpdateItemsOnScreen();
        }
    }

    private void UpdateItemsOnScreen()
    {
        List<ItemSpot> items = Enumerable.Range(0, GROUND_ITEMS_COUNT)
            .Select(slot => GROUND_ITEMS_OFFSET + slot * GROUND_ITEMS_ENTRY_SIZE)
            .Select(offset => (Id: mem.ReadByte(ram.A(offset)), TileX: mem.ReadInt16(ram.A(offset + GROUND_ITEMS_TILE_X_INDEX)), TileY: mem.ReadInt16(ram.A(offset + GROUND_ITEMS_TILE_Y_INDEX))))
            .Where(item => item.Id < ScreenItems.ITEM_COUNT)
            .Select(item => new ItemSpot(ScreenItems.ReadItem(mem, ram, item.Id), item.TileX, item.TileY))
            .ToList();

        if (items.SequenceEqual(ItemsOnScreen))
        {
            return;
        }

        ItemsOnScreen = items;

        EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
    }
}