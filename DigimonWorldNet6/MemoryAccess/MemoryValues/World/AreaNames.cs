using System.Text;
using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

public static class AreaNames
{
    // The game has an entry of 16 bytes for every screen: the name of its files, and the number of its area name at the end.
    private const int SCREENS_OFFSET = 0x001292D4;
    private const int SCREENS_ENTRY_SIZE = 16;
    private const int SCREENS_FILE_NAME_LENGTH = 10;
    private const int SCREENS_AREA_NAME_INDEX = 15;
    private const int AREA_NAME_POINTERS_OFFSET = 0x001291BC;
    private const int AREA_NAME_COUNT = 70;
    private const int AREA_NAME_LENGTH = 25;
    private const int POINTER_MASK = 0x001FFFFF;

    public static string Read(ProcessMemory mem, PsxRam ram, byte screen)
    {
        byte areaName = mem.ReadByte(ram.A(SCREENS_OFFSET + screen * SCREENS_ENTRY_SIZE + SCREENS_AREA_NAME_INDEX));

        return areaName < AREA_NAME_COUNT
            ? ReadText(mem, ram, mem.ReadInt32(ram.A(AREA_NAME_POINTERS_OFFSET + areaName * 4)) & POINTER_MASK, AREA_NAME_LENGTH)
            : string.Empty;
    }

    /// <returns>The name of the files of the screen on the disc, without extension. Empty when the game does not have this screen.</returns>
    public static string ReadFileName(ProcessMemory mem, PsxRam ram, byte screen) => ReadText(mem, ram, SCREENS_OFFSET + screen * SCREENS_ENTRY_SIZE, SCREENS_FILE_NAME_LENGTH);

    private static string ReadText(ProcessMemory mem, PsxRam ram, int offset, int length) => Encoding.ASCII.GetString(mem.ReadBytes(ram.A(offset), length)).Split('\0')[0].Trim();
}