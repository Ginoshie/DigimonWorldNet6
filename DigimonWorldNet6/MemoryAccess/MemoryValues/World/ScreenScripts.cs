using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Reads the two scripts of the screen the player is on, and what they use.
/// </summary>
public sealed class ScreenScripts(ProcessMemory mem, PsxRam ram)
{
    // The game only decides what appears when the player enters a screen. The second read is for when the first one came while the script was still loading.
    private const int READS_PER_SCREEN = 2;

    private const int CURRENT_SCREEN_OFFSET = 0x00134DA8;
    // The script that belongs to the screen, and the one that is loaded. They differ while the game loads.
    private const int SCREEN_SCRIPT_ID_OFFSET = 0x00134FC0;
    private const int LOADED_SCRIPT_ID_OFFSET = 0x00134FC2;
    private const int SCREEN_SCRIPT_OFFSET = 0x001B9ED8;
    private const int SCREEN_SCRIPT_SIZE = 0x4000;
    // One script for the whole game, with a section for every screen.
    private const int DIGIMON_SCRIPT_OFFSET = 0x001B1D30;
    private const int DIGIMON_SCRIPT_SIZE = 0x61A8;

    private const int TRIGGERS_OFFSET = 0x001BDFCD;
    private const int TRIGGERS_SIZE = 100;
    private const int VARIABLES_OFFSET = 0x001BE031;
    private const int VARIABLES_SIZE = 256;

    // Counts the frames that are played, 20 per second. This is more than the game can do between two checks, also when the emulator fast forwards.
    private const int PLAYTIME_OFFSET = 0x00134F00;
    private const int MAXIMUM_FRAMES_PER_CHECK = 600;

    private int _readsLeft;
    private int _playtime;

    public byte? Screen { get; private set; }

    /// <summary>
    /// A save state can bring the player to another moment on the same screen. The play time then jumps, and the screen counts as a new one.
    /// </summary>
    /// <remarks>Also call this during a battle, because the time goes on.</remarks>
    public void FollowPlaytime()
    {
        int playtime = mem.ReadInt32(ram.A(PLAYTIME_OFFSET));

        if (playtime < _playtime || playtime > _playtime + MAXIMUM_FRAMES_PER_CHECK)
        {
            Screen = null;
        }

        _playtime = playtime;
    }

    /// <returns>True when the player entered another screen and its script is loaded.</returns>
    public bool HasNewScreen()
    {
        byte screen = mem.ReadByte(ram.A(CURRENT_SCREEN_OFFSET));

        if (screen != Screen)
        {
            Screen = screen;
            _readsLeft = READS_PER_SCREEN;
        }

        if (_readsLeft == 0 || mem.ReadInt16(ram.A(SCREEN_SCRIPT_ID_OFFSET)) != mem.ReadInt16(ram.A(LOADED_SCRIPT_ID_OFFSET)))
        {
            return false;
        }

        _readsLeft--;

        return true;
    }

    /// <summary>What happens on the screen: the items, the conversations and the doors.</summary>
    public GameScript ReadScreenScript() => new(mem.ReadBytes(ram.A(SCREEN_SCRIPT_OFFSET), SCREEN_SCRIPT_SIZE));

    public GameScript ReadDigimonScript() => new(mem.ReadBytes(ram.A(DIGIMON_SCRIPT_OFFSET), DIGIMON_SCRIPT_SIZE));

    public Func<int, bool> ReadTriggers() => CreateTriggers(ReadTriggerBytes());

    public byte[] ReadTriggerBytes() => mem.ReadBytes(ram.A(TRIGGERS_OFFSET), TRIGGERS_SIZE);

    public static Func<int, bool> CreateTriggers(byte[] triggers) => trigger => trigger / 8 < triggers.Length && (triggers[trigger / 8] & 1 << trigger % 8) != 0;

    public Func<byte, byte> ReadVariables()
    {
        byte[] variables = mem.ReadBytes(ram.A(VARIABLES_OFFSET), VARIABLES_SIZE);

        return variable => variables[variable];
    }
}