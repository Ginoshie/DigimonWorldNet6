namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Follows the script that places the Digimon of a screen, for every hour of the day.
/// </summary>
/// <remarks>When the game rolls a random number, every value it can have is followed, with its chance.</remarks>
public sealed class DigimonSpawnScript(GameScript script, Func<int, bool> isTriggerSet, Func<byte, byte> readVariable)
{
    private const int HOURS_PER_DAY = 24;
    // Far more than a real script needs. A script that is still loading could go around forever.
    private const int MAXIMUM_STEPS = 5000;

    private const byte SET_VARIABLE = 0x1E;
    private const byte ADD_TO_VARIABLE = 0x1F;
    private const byte STORE_RANDOM = 0x24;
    private const byte PLACE_DIGIMON = 0x47;
    private const byte ENEMY = 1;

    // What the command that places a Digimon has after its number: who it is, and which place of the screen it gets.
    private const int DIGIMON_INDEX = 1;
    private const int PLACE_INDEX = 2;

    // The script puts the time in these variables before it compares it.
    internal const byte HOUR_VARIABLE = 107;
    private const byte MINUTE_VARIABLE = 108;
    // One screen is empty for a few minutes around noon and midnight. That is not worth showing.
    private const byte MINUTE = 30;

    private int _stepsLeft;

    /// <returns>The Digimon IDs in the order of the script, with the hours in which they can be placed when the player enters the screen, and the chance of it.</returns>
    public List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> GetSpawns(int screen)
    {
        Dictionary<byte, (List<int> Hours, double Chance)> spawns = [];
        HashSet<byte> enemies = [];

        foreach ((int hour, Dictionary<byte, double> chances) in FollowDay(screen, DIGIMON_INDEX, enemies).Index())
        {
            foreach ((byte digimon, double chance) in chances)
            {
                (List<int> hours, double highest) = spawns.GetValueOrDefault(digimon, ([], 0));
                hours.Add(hour);
                spawns[digimon] = (hours, Math.Max(highest, chance));
            }
        }

        return spawns.Select(spawn => (spawn.Key, spawn.Value.Hours, spawn.Value.Chance, enemies.Contains(spawn.Key))).ToList();
    }

    /// <returns>The numbers of the places of the screen that get a Digimon, with the chance of it for every hour of the day.</returns>
    public List<(byte Place, IReadOnlyList<double> Chances, bool IsEnemy)> GetPlaces(int screen)
    {
        HashSet<byte> enemies = [];
        List<Dictionary<byte, double>> hours = FollowDay(screen, PLACE_INDEX, enemies);

        return hours
            .SelectMany(chances => chances.Keys)
            .Distinct()
            .Order()
            .Select(place => (place, (IReadOnlyList<double>)hours.Select(chances => Math.Min(chances.GetValueOrDefault(place), 1)).ToList(), enemies.Contains(place)))
            .ToList();
    }

    /// <param name="keyIndex">What to count the chances of: every Digimon, or every place.</param>
    /// <returns>The chances for every hour. Empty when the script does not have this screen.</returns>
    private List<Dictionary<byte, double>> FollowDay(int screen, int keyIndex, HashSet<byte> enemies)
    {
        List<Dictionary<byte, double>> hours = [];

        if (script.FindSection(screen) is not { } start)
        {
            return hours;
        }

        for (int hour = 0; hour < HOURS_PER_DAY; hour++)
        {
            Dictionary<byte, double> chances = [];
            _stepsLeft = MAXIMUM_STEPS;
            Follow(start, 1, new Dictionary<byte, byte[]> { [HOUR_VARIABLE] = [(byte)hour], [MINUTE_VARIABLE] = [MINUTE] }, [], keyIndex, chances, enemies);
            hours.Add(chances);
        }

        return hours;
    }

    /// <param name="chance">The chance to get to this place.</param>
    /// <param name="variables">The variables that the script changed, with every value they can have. More than one is a random number.</param>
    /// <param name="placed">What is placed on the way to this place.</param>
    private void Follow(int position, double chance, Dictionary<byte, byte[]> variables, HashSet<byte> placed, int keyIndex, Dictionary<byte, double> chances, HashSet<byte> enemies)
    {
        while (_stepsLeft-- > 0)
        {
            byte variable = script.ReadByte(position + 2);
            byte value = script.ReadByte(position + 3);

            switch (script.ReadByte(position))
            {
                case PLACE_DIGIMON:
                    byte key = script.ReadByte(position + keyIndex);

                    if (placed.Add(key))
                    {
                        chances[key] = chances.GetValueOrDefault(key) + chance;
                    }

                    if (value == ENEMY)
                    {
                        enemies.Add(key);
                    }

                    break;
                case SET_VARIABLE:
                    variables[variable] = [value];
                    break;
                case ADD_TO_VARIABLE:
                    variables[variable] = [(byte)Math.Min(Read(variables, variable) + value, byte.MaxValue)];
                    break;
                case STORE_RANDOM:
                    variables[variable] = Enumerable.Range(0, value + 1).Select(number => (byte)number).ToArray();
                    break;
            }

            List<(int Position, double Chance, Dictionary<byte, byte[]> Variables)> next = GetNext(position, variables).ToList();

            if (next.Count == 0)
            {
                return;
            }

            foreach ((int place, double part, Dictionary<byte, byte[]> branchVariables) in next.Skip(1))
            {
                Follow(place, chance * part, new Dictionary<byte, byte[]>(branchVariables), [.. placed], keyIndex, chances, enemies);
            }

            position = next[0].Position;
            chance *= next[0].Chance;
            variables = next[0].Variables;
        }
    }

    /// <returns>The places where the script can go on, with the part of the chance that goes there.</returns>
    private IEnumerable<(int Position, double Chance, Dictionary<byte, byte[]> Variables)> GetNext(int position, Dictionary<byte, byte[]> variables)
    {
        if (script.ReadByte(position) != GameScript.IF)
        {
            return script.GetNext(position).Distinct().Select(next => (next, 1.0, variables));
        }

        foreach (ScriptCondition condition in script.ReadIf(position).Conditions)
        {
            if (condition.ChecksVariable && variables.TryGetValue(condition.Variable, out byte[]? values) && values.Length > 1)
            {
                // Values with the same result stay together, because the script can check the same number again.
                return values
                    .GroupBy(value => Evaluate(position, new Dictionary<byte, byte[]>(variables) { [condition.Variable] = [value] }))
                    .Where(group => group.Key != null)
                    .Select(group => (group.Key!.Value, (double)group.Count() / values.Length, new Dictionary<byte, byte[]>(variables) { [condition.Variable] = [.. group] }));
            }
        }

        return Evaluate(position, variables) is { } result ? [(result, 1.0, variables)] : [];
    }

    private int? Evaluate(int position, Dictionary<byte, byte[]> variables) => script.EvaluateIf(position, isTriggerSet, variable => Read(variables, variable));

    private byte Read(Dictionary<byte, byte[]> variables, byte variable) => variables.TryGetValue(variable, out byte[]? values) ? values[0] : readVariable(variable);
}