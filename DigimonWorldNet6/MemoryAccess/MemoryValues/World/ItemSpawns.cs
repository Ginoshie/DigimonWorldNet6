using System.Text;
using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The items that can appear on the screen the player is on.
/// </summary>
public sealed class ItemSpawns(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    // The game only places items when the player enters a screen. The second read is for when the first one came while the script was still loading.
    private const int READS_PER_SCREEN = 2;

    private const int CURRENT_SCREEN_OFFSET = 0x00134DA8;
    // The script that belongs to the screen, and the one that is loaded. They differ while the game loads.
    private const int SCREEN_SCRIPT_ID_OFFSET = 0x00134FC0;
    private const int LOADED_SCRIPT_ID_OFFSET = 0x00134FC2;
    private const int SCRIPT_OFFSET = 0x001B9ED8;
    private const int SCRIPT_SIZE = 0x4000;

    private const int TRIGGERS_OFFSET = 0x001BDFCD;
    private const int TRIGGERS_SIZE = 100;
    private const int VARIABLES_OFFSET = 0x001BE031;
    private const int VARIABLES_SIZE = 256;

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

    private byte? _screen;
    private int _readsLeft;

    private ItemSpawns() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ItemSpawns Empty { get; } = new();

    public string AreaName { get; private set; } = string.Empty;

    public IReadOnlyList<ItemSpawn> Spawns { get; private set; } = [];

    protected override void OnUpdateData()
    {
        byte screen = mem.ReadByte(ram.A(CURRENT_SCREEN_OFFSET));

        if (screen != _screen)
        {
            _screen = screen;
            _readsLeft = READS_PER_SCREEN;
        }

        if (_readsLeft == 0 || mem.ReadInt16(ram.A(SCREEN_SCRIPT_ID_OFFSET)) != mem.ReadInt16(ram.A(LOADED_SCRIPT_ID_OFFSET)))
        {
            return;
        }

        _readsLeft--;
        AreaName = ReadAreaName(screen);
        Spawns = ReadSpawns();

        EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
    }

    private List<ItemSpawn> ReadSpawns()
    {
        byte[] triggers = mem.ReadBytes(ram.A(TRIGGERS_OFFSET), TRIGGERS_SIZE);
        byte[] variables = mem.ReadBytes(ram.A(VARIABLES_OFFSET), VARIABLES_SIZE);

        ItemSpawnScript script = new(
            mem.ReadBytes(ram.A(SCRIPT_OFFSET), SCRIPT_SIZE),
            trigger => trigger / 8 < TRIGGERS_SIZE && (triggers[trigger / 8] & 1 << trigger % 8) != 0,
            variable => variables[variable]);

        return script.GetSpawns()
            .Where(spawn => spawn.Item < ITEM_COUNT)
            .Select(spawn => new ItemSpawn(ReadText(ITEMS_OFFSET + spawn.Item * ITEMS_ENTRY_SIZE, ITEM_NAME_LENGTH), Math.Round(spawn.Chance * 100, 2)))
            .ToList();
    }

    private string ReadAreaName(byte screen)
    {
        byte areaName = mem.ReadByte(ram.A(SCREENS_OFFSET + screen * SCREENS_ENTRY_SIZE + SCREENS_AREA_NAME_INDEX));

        return areaName < AREA_NAME_COUNT
            ? ReadText(mem.ReadInt32(ram.A(AREA_NAME_POINTERS_OFFSET + areaName * 4)) & POINTER_MASK, AREA_NAME_LENGTH)
            : string.Empty;
    }

    private string ReadText(int offset, int length) => Encoding.ASCII.GetString(mem.ReadBytes(ram.A(offset), length)).Split('\0')[0].Trim();
}