using System.Text;
using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

public static class DigimonNames
{
    private const int NAMES_OFFSET = 0x0012CEB4;
    private const int NAMES_ENTRY_SIZE = 52;
    private const int NAME_LENGTH = 20;

    // The game calls the wild MetalMamemon "MetalGreymon".
    private const int WILD_METAL_MAMEMON = 149;
    private const int METAL_MAMEMON = 27;

    public const int COUNT = 180;

    public static string Read(ProcessMemory mem, PsxRam ram, int id)
    {
        int entry = id == WILD_METAL_MAMEMON ? METAL_MAMEMON : id;

        return Encoding.ASCII.GetString(mem.ReadBytes(ram.A(NAMES_OFFSET + entry * NAMES_ENTRY_SIZE), NAME_LENGTH)).Split('\0')[0];
    }
}