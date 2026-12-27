namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Follows the script that the game runs when the player enters a screen, and adds up the chance that it places an item.
/// </summary>
/// <remarks>The game rolls a random number into one of its variables, compares it, and skips the item when the roll is too high.</remarks>
public sealed class ItemSpawnScript(GameScript script, Func<int, bool> isTriggerSet, Func<byte, byte> readVariable)
{
    private const int ENTER_SCREEN_SECTION = 0xFE;

    private const byte JUMP = 0x16;
    private const byte STORE_RANDOM = 0x24;
    private const byte SPAWN_ITEM = 0x74;

    // The chance to get to each place in the script, for every value the last roll can have.
    private readonly SortedDictionary<int, double[]> _chances = [];

    private byte? _rolledVariable;

    /// <returns>The item IDs with their chance from 0 to 1 and their tile, in the order of the script.</returns>
    public List<(byte Item, double Chance, short TileX, short TileY)> GetSpawns() => GetSpawns(null);

    /// <returns>The chance from 0 to 1 that the item appears at least once.</returns>
    public double GetChance(byte item) => GetSpawns(item).Where(spawn => spawn.Item == item).Sum(spawn => spawn.Chance);

    /// <param name="lastItem">The script stops when it places this item.</param>
    private List<(byte Item, double Chance, short TileX, short TileY)> GetSpawns(byte? lastItem)
    {
        List<(byte Item, double Chance, short TileX, short TileY)> spawns = [];

        if (script.FindSection(ENTER_SCREEN_SECTION) is not { } start)
        {
            return spawns;
        }

        _rolledVariable = null;
        _chances[start] = CreateChances();
        _chances[start][0] = 1;

        // The script only jumps forward, so the lowest place has been reached from everywhere it can be reached from.
        while (_chances.Count > 0)
        {
            (int position, double[] chances) = _chances.First();
            _chances.Remove(position);

            switch (script.ReadByte(position))
            {
                case SPAWN_ITEM:
                    byte item = script.ReadByte(position + 1);
                    spawns.Add((item, chances.Sum(), (short)script.ReadUInt16(position + 2), (short)script.ReadUInt16(position + 4)));

                    if (item != lastItem)
                    {
                        Continue(position, position + 6, chances);
                    }

                    break;
                case STORE_RANDOM:
                    _rolledVariable = script.ReadByte(position + 2);
                    Continue(position, position + 4, Roll(chances.Sum(), script.ReadByte(position + 3)));
                    break;
                case GameScript.IF:
                    Branch(position, chances);
                    break;
                case JUMP:
                    Continue(position, script.ReadUInt16(position + 2), chances);
                    break;
                default:
                    if (script.GetLength(position) is { } length)
                    {
                        Continue(position, position + length, chances);
                    }

                    break;
            }
        }

        return spawns;
    }

    private static double[] CreateChances() => new double[byte.MaxValue + 1];

    private static double[] Roll(double chance, byte maximum)
    {
        double[] chances = CreateChances();
        Array.Fill(chances, chance / (maximum + 1), 0, maximum + 1);

        return chances;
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
            byte value = (byte)roll;

            if (chances[roll] > 0 && script.EvaluateIf(position, isTriggerSet, variable => variable == _rolledVariable ? value : readVariable(variable)) is { } next)
            {
                Continue(position, next, roll, chances[roll]);
            }
        }
    }
}