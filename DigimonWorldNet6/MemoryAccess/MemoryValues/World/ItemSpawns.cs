using System.Text;
using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The items that lie on the screen the player is on, and the items that can appear there.
/// </summary>
public sealed class ItemSpawns(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    private const int SCREENS_OFFSET = 0x001292D4;
    private const int SCREENS_ENTRY_SIZE = 16;
    private const int SCREENS_AREA_NAME_INDEX = 15;
    private const int AREA_NAME_POINTERS_OFFSET = 0x001291BC;
    private const int AREA_NAME_COUNT = 70;
    private const int AREA_NAME_LENGTH = 25;
    private const int POINTER_MASK = 0x001FFFFF;

    private const int ITEMS_OFFSET = 0x001269DC;
    private const int ITEMS_ENTRY_SIZE = 32;
    private const int ITEM_NAME_LENGTH = 20;
    private const int ITEM_COUNT = 128;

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
            .Where(item => item.Id < ITEM_COUNT)
            .Select(item => new ItemSpot(ReadItem(item.Id), item.TileX, item.TileY))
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
        AreaName = ReadAreaName(_scripts.Screen!.Value);
        ReadPossibleItems();

        EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
    }

    private void ReadPossibleItems()
    {
        ItemSpawnScript script = new(_scripts.ReadScreenScript(), _scripts.ReadTriggers(), _scripts.ReadVariables());

        PossibleSpots = script.GetSpawns()
            .Where(spawn => spawn.Item < ITEM_COUNT && spawn.Chance > 0)
            .GroupBy(spawn => (spawn.Item, spawn.TileX, spawn.TileY))
            .Select(group => new ItemSpot(ReadItem(group.Key.Item), group.Key.TileX, group.Key.TileY, Math.Min(group.Sum(spawn => spawn.Chance), 1)))
            .OrderByDescending(spot => spot.Chance)
            .ToList();

        PossibleItems = PossibleSpots
            .Select(spot => spot.Item)
            .Distinct()
            .Select(item => new PossibleItem(item, script.GetChance(item.Id)))
            .OrderByDescending(item => item.Chance)
            .ToList();
    }

    private Item ReadItem(byte id) => new(id, ReadText(ITEMS_OFFSET + id * ITEMS_ENTRY_SIZE, ITEM_NAME_LENGTH));

    private string ReadAreaName(byte screen)
    {
        byte areaName = mem.ReadByte(ram.A(SCREENS_OFFSET + screen * SCREENS_ENTRY_SIZE + SCREENS_AREA_NAME_INDEX));

        return areaName < AREA_NAME_COUNT
            ? ReadText(mem.ReadInt32(ram.A(AREA_NAME_POINTERS_OFFSET + areaName * 4)) & POINTER_MASK, AREA_NAME_LENGTH)
            : string.Empty;
    }

    private string ReadText(int offset, int length) => Encoding.ASCII.GetString(mem.ReadBytes(ram.A(offset), length)).Split('\0')[0].Trim();
}