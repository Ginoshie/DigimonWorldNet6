using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The items that lie on the screen the player is on, and the items that can appear there.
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

    public string AreaName { get; private set; } = string.Empty;

    public IReadOnlyList<ItemSpot> ItemsOnScreen { get; private set; } = [];

    /// <summary>The most likely one first.</summary>
    public IReadOnlyList<PossibleItem> PossibleItems { get; private set; } = [];

    /// <summary>Every spot where an item can appear, the most likely one first.</summary>
    public IReadOnlyList<ItemSpot> PossibleSpots { get; private set; } = [];

    protected override void OnUpdateData()
    {
        _scripts.FollowPlaytime();

        if (GameState.IsInBattle(mem, ram))
        {
            return;
        }

        UpdatePossibleItems();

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

    private void UpdatePossibleItems()
    {
        if (!_scripts.HasNewScreen())
        {
            return;
        }

        Screen = _scripts.Screen;
        AreaName = AreaNames.Read(mem, ram, _scripts.Screen!.Value);

        ScreenItems items = ScreenItems.Read(mem, ram, new ItemSpawnScript(_scripts.ReadScreenScript(), _scripts.ReadTriggers(), _scripts.ReadVariables()));
        PossibleItems = items.Items;
        PossibleSpots = items.Spots;

        EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
    }
}