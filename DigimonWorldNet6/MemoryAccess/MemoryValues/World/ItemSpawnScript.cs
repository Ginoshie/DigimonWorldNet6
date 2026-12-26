namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Follows the script that the game runs when the player enters a screen, and adds up the chance that it places an item.
/// </summary>
/// <remarks>The game rolls a random number into one of its variables, compares it, and skips the item when the roll is too high.</remarks>
public sealed class ItemSpawnScript(byte[] script, Func<int, bool> isTriggerSet, Func<byte, byte> readVariable)
{
    private const int ENTER_SCREEN_SECTION = 0xFE;
    private const int END_OF_SECTIONS = 0xFFFF;

    private const byte JUMP = 0x16;
    private const byte IF = 0x19;
    private const byte STORE_RANDOM = 0x24;
    private const byte SPAWN_ITEM = 0x74;

    // The chance to get to each place in the script, for every value the last roll can have.
    private readonly SortedDictionary<int, double[]> _chances = [];

    private byte? _rolledVariable;

    /// <returns>The item IDs with their chance from 0 to 1, in the order of the script.</returns>
    public List<(byte Item, double Chance)> GetSpawns()
    {
        List<(byte Item, double Chance)> spawns = [];

        if (FindEnterScreenSection() is not { } start)
        {
            return spawns;
        }

        _chances[start] = CreateChances();
        _chances[start][0] = 1;

        // The script only jumps forward, so the lowest place has been reached from everywhere it can be reached from.
        while (_chances.Count > 0)
        {
            (int position, double[] chances) = _chances.First();
            _chances.Remove(position);

            switch (ReadByte(position))
            {
                case SPAWN_ITEM:
                    spawns.Add((ReadByte(position + 1), chances.Sum()));
                    Continue(position, position + 6, chances);
                    break;
                case STORE_RANDOM:
                    _rolledVariable = ReadByte(position + 2);
                    Continue(position, position + 4, Roll(chances.Sum(), ReadByte(position + 3)));
                    break;
                case IF:
                    Branch(position, chances);
                    break;
                case JUMP:
                    Continue(position, ReadUInt16(position + 2), chances);
                    break;
                default:
                    if (GetLength(ReadByte(position)) is { } length)
                    {
                        Continue(position, position + length, chances);
                    }

                    break;
            }
        }

        return spawns;
    }

    /// <returns>The length of the other commands that stand between the items, or null at the end of the script or for a command that is never there.</returns>
    private static int? GetLength(byte command) => command switch
    {
        0x46 => 2, // Load a Digimon
        0x47 => 4, // Place a Digimon
        0x57 => 4, // Show or hide an object
        0x75 => 12, // Place a chest
        0x7C => 8, // Block a part of the screen
        _ => null
    };

    private static double[] CreateChances() => new double[byte.MaxValue + 1];

    private static double[] Roll(double chance, byte maximum)
    {
        double[] chances = CreateChances();
        Array.Fill(chances, chance / (maximum + 1), 0, maximum + 1);

        return chances;
    }

    private int? FindEnterScreenSection()
    {
        for (int entry = 2; ReadUInt16(entry) != END_OF_SECTIONS; entry += 4)
        {
            if (ReadUInt16(entry) == ENTER_SCREEN_SECTION)
            {
                return ReadUInt16(entry + 2);
            }
        }

        return null;
    }

    private void Continue(int from, int to, double[] chances)
    {
        for (int roll = 0; roll < chances.Length; roll++)
        {
            Continue(from, to, roll, chances[roll]);
        }
    }

    private void Continue(int from, int to, int roll, double chance)
    {
        if (chance == 0 || to <= from)
        {
            return;
        }

        if (!_chances.TryGetValue(to, out double[]? chances))
        {
            chances = CreateChances();
            _chances[to] = chances;
        }

        chances[roll] += chance;
    }

    private void Branch(int position, double[] chances)
    {
        for (int roll = 0; roll < chances.Length; roll++)
        {
            if (chances[roll] > 0 && EvaluateIf(position + 2, (byte)roll) is { } next)
            {
                Continue(position, next, roll, chances[roll]);
            }
        }
    }

    /// <returns>Where the script goes on, or null for a condition that is never used for items.</returns>
    private int? EvaluateIf(int position, byte roll)
    {
        bool result = false;

        while (true)
        {
            byte condition = ReadByte(position);
            position += 2;

            if (condition == IF)
            {
                return position;
            }

            int argument = ReadUInt16(position);
            position += 2;
            bool isMet;

            switch (condition & 0x38)
            {
                case 0x00:
                    isMet = isTriggerSet(argument) == ((condition & 7) == 0);
                    break;
                case 0x08:
                    byte variable = (byte)argument;
                    isMet = Compare(condition & 7, variable == _rolledVariable ? roll : readVariable(variable), argument >> 8);
                    break;
                case 0x10:
                    if (result)
                    {
                        return argument;
                    }

                    continue;
                case 0x18:
                    if (!result)
                    {
                        return argument;
                    }

                    continue;
                default:
                    return null;
            }

            result = (condition & 0xC0) switch
            {
                0x00 => isMet,
                0x40 => result || isMet,
                _ => result && isMet
            };
        }
    }

    private static bool Compare(int comparison, int left, int right) => comparison switch
    {
        0 => left == right,
        1 => left != right,
        2 => left >= right,
        3 => left <= right,
        4 => left > right,
        5 => left < right,
        _ => false
    };

    // Past the end it reads as the end of the script, so a script that is still loading does no harm.
    private byte ReadByte(int position) => position < script.Length ? script[position] : (byte)0xFF;

    private int ReadUInt16(int position) => ReadByte(position) | ReadByte(position + 1) << 8;
}