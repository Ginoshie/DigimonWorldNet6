using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

internal static class GameState
{
    private const int GAME_STATE_OFFSET = 0x00134F0A;
    private const byte WALKING_AROUND = 0;

    /// <remarks>In a battle the game puts other data in the place of the screen, and hides the Digimon that are not in it.</remarks>
    public static bool IsInBattle(ProcessMemory mem, PsxRam ram) => mem.ReadByte(ram.A(GAME_STATE_OFFSET)) != WALKING_AROUND;
}