namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Finds the way through a script of the game. A script has numbered sections with commands of different lengths.
/// </summary>
public sealed class GameScript(byte[] script)
{
    private const int END_OF_SECTIONS = 0xFFFF;

    private const byte SELECTION = 0x10;
    private const byte JUMP_AND_COME_BACK = 0x13;
    private const byte JUMP = 0x16;
    private const byte SWITCH = 0x18;
    public const byte IF = 0x19;
    private const byte TEXT = 0x1A;
    private const byte VALUES = 0x6B;
    public const byte GO_TO_SCREEN = 0x4B;

    /// <returns>Where the section starts, or null when the script does not have it.</returns>
    public int? FindSection(int section)
    {
        foreach ((int id, int start) in GetSections())
        {
            if (id == section)
            {
                return start;
            }
        }

        return null;
    }

    public IEnumerable<(int Id, int Start)> GetSections()
    {
        for (int entry = 2; ReadUInt16(entry) != END_OF_SECTIONS; entry += 4)
        {
            yield return (ReadUInt16(entry), ReadUInt16(entry + 2));
        }
    }

    // Past the end it reads as the end of the script, so a script that is still loading does no harm.
    public byte ReadByte(int position) => position < script.Length ? script[position] : (byte)0xFF;

    public int ReadUInt16(int position) => ReadByte(position) | ReadByte(position + 1) << 8;

    /// <returns>Every place where the script can go on after a command, whatever the conditions are.</returns>
    public IEnumerable<int> GetNext(int position)
    {
        switch (ReadByte(position))
        {
            case SELECTION:
                return Enumerable.Range(0, ReadByte(position + 1)).Select(index => ReadUInt16(position + 2 + index * 2));
            case JUMP:
                return [ReadUInt16(position + 2)];
            case JUMP_AND_COME_BACK:
                return [ReadUInt16(position + 2), position + 4];
            case SWITCH:
                return Enumerable.Range(0, ReadUInt16(position + 2)).Select(index => ReadUInt16(position + 4 + index * 2));
            case IF:
                (List<ScriptCondition> conditions, int end) = ReadIf(position);

                return [.. conditions.Where(condition => condition.IsJump).Select(condition => condition.Argument), end];
            default:
                return GetLength(position) is { } length ? [position + length] : [];
        }
    }

    /// <returns>Every command that can be reached, whatever the conditions are.</returns>
    public SortedSet<int> GetReachable(int start)
    {
        SortedSet<int> reachable = [];
        Stack<int> positions = new([start]);

        while (positions.TryPop(out int position))
        {
            if (!reachable.Add(position))
            {
                continue;
            }

            foreach (int next in GetNext(position))
            {
                positions.Push(next);
            }
        }

        return reachable;
    }

    /// <returns>Null at the end of a section and for a command that goes on somewhere else.</returns>
    public int? GetLength(int position)
    {
        switch (ReadByte(position))
        {
            case TEXT:
                return FindEndOfText(position + 2) - position;
            case VALUES:
                int end = position + 2;

                while (ReadByte(end) != 0xFF)
                {
                    end++;
                }

                return end + 1 - position;
            case 0x11 or 0x12 or 0x1B or 0x21 or 0x22 or 0x23 or 0x25 or 0x27 or 0x2D or 0x2E or 0x2F or 0x30 or 0x37 or 0x3D or 0x3E
                or 0x46 or 0x48 or 0x49 or 0x4A or 0x54 or 0x58 or 0x5B or 0x5C or 0x5D or 0x5E or 0x5F or 0x64 or 0x65 or 0x66 or 0x69 or 0x76 or 0x78 or 0x79 or 0x7B:
                return 2;
            case 0x1C or 0x1D or 0x1E or 0x1F or 0x20 or 0x24 or 0x26 or 0x28 or 0x29 or 0x31 or 0x32 or 0x33 or 0x34 or 0x35 or 0x36 or 0x3A or 0x3B or 0x3C or 0x3F
                or 0x47 or 0x4B or 0x4C or 0x4D or 0x50 or 0x51 or 0x53 or 0x56 or 0x57 or 0x5A or 0x67 or 0x68 or 0x6A or 0x6D or 0x6F or 0x70 or 0x7A or 0x7E:
                return 4;
            case 0x14 or 0x2A or 0x2B or 0x38 or 0x39 or 0x4F or 0x72 or 0x73 or 0x74 or 0x77 or 0xFB:
                return 6;
            case 0x4E or 0x52 or 0x55 or 0x6C or 0x6E or 0x7C:
                return 8;
            case 0x2C or 0x71 or 0x7D:
                return 10;
            case 0x75:
                return 12;
            default:
                return null;
        }
    }

    /// <returns>The conditions of an "if", and where the script goes on when none of them jumps.</returns>
    public (List<ScriptCondition> Conditions, int End) ReadIf(int position)
    {
        List<ScriptCondition> conditions = [];
        position += 2;

        while (ReadByte(position) is not (IF or 0xFF))
        {
            ScriptCondition condition = new(ReadByte(position), ReadUInt16(position + 2));
            conditions.Add(condition);
            position += condition.Length;
        }

        return (conditions, position + 2);
    }

    /// <returns>Where the script goes on, or null when it depends on something else than triggers and variables, like the money of the player.</returns>
    public int? EvaluateIf(int position, Func<int, bool> isTriggerSet, Func<byte, byte> readVariable)
    {
        (List<ScriptCondition> conditions, int end) = ReadIf(position);
        bool result = false;

        foreach (ScriptCondition condition in conditions)
        {
            if (condition.IsJump)
            {
                if (result == condition.JumpsWhen)
                {
                    return condition.Argument;
                }

                continue;
            }

            if (condition.IsMet(isTriggerSet, readVariable) is not { } isMet)
            {
                return null;
            }

            result = condition.Combine(result, isMet);
        }

        return end;
    }

    // A text can have an empty character in the middle. Then another character follows, which is never the number of a command.
    private int FindEndOfText(int position)
    {
        while (position < script.Length && (ReadUInt16(position) != 0 || ReadByte(position + 2) is >= 0x80 and < 0xFB))
        {
            position += 2;
        }

        return position + 2;
    }
}