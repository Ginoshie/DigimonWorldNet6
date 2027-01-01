using MemoryAccess.MemoryValues.World;

namespace MemoryAccess.Disc;

/// <summary>
/// Follows a script for every progress that a player can have, and gives the highest chance that something appears.
/// </summary>
/// <remarks>What depends on the player, like a trigger, can go both ways. A random number and the time are known, because the script sets them itself.</remarks>
/// <param name="isTriggerSet">What the player has done. Null to follow every progress.</param>
public sealed class PossibleSpawns(GameScript script, Func<int, bool>? isTriggerSet = null)
{
    private const int ENTER_SCREEN_SECTION = 0xFE;
    private const int HOURS_PER_DAY = 24;
    // Far more than a real script needs. A damaged one could go around forever.
    private const int MAXIMUM_STEPS = 50000;

    private const byte SET_VARIABLE = 0x1E;
    private const byte ADD_TO_VARIABLE = 0x1F;
    private const byte STORE_RANDOM = 0x24;
    private const byte PLACE_DIGIMON = 0x47;
    private const byte SPAWN_ITEM = 0x74;
    private const byte ENEMY = 1;

    // The script puts the time in these variables before it compares it.
    private const byte HOUR_VARIABLE = 107;
    private const byte MINUTE_VARIABLE = 108;
    // One screen is empty for a few minutes around noon and midnight. That is not worth showing.
    private const byte MINUTE = 30;

    // Before the end of the intro, there are test characters of the developers in Native Forest.
    private const int INTRO_IS_OVER = 54;
    // Only set during the intro: Jijimon and Tokomon are then in front of the house.
    private const int INTRO_IS_IN_THE_HOUSE = 55;

    private readonly Dictionary<(int Position, string Variables), double> _found = [];
    private int _stepsLeft;

    /// <returns>The Digimon IDs, with the chance for every hour of the day.</returns>
    public List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> GetDigimon(int screen) => GetPlaced(screen, 1);

    /// <returns>The numbers of the places of the screen that can get a Digimon, with the chance for every hour of the day.</returns>
    public List<(byte Place, IReadOnlyList<double> Chances, bool IsEnemy)> GetPlaces(int screen) => GetPlaced(screen, 2);

    /// <returns>Every item with its tile, and the chance that it lies there.</returns>
    public List<(byte Item, double Chance, short TileX, short TileY)> GetItems()
    {
        if (script.FindSection(ENTER_SCREEN_SECTION) is not { } start)
        {
            return [];
        }

        return FindCommands(start, SPAWN_ITEM)
            .Select(position => (Item: script.ReadByte(position + 1), TileX: (short)script.ReadUInt16(position + 2), TileY: (short)script.ReadUInt16(position + 4)))
            .Distinct()
            .Select(spot => (spot.Item, GetChance(start, [], position => IsItem(position, spot.Item) && (short)script.ReadUInt16(position + 2) == spot.TileX && (short)script.ReadUInt16(position + 4) == spot.TileY), spot.TileX, spot.TileY))
            .ToList();
    }

    /// <summary>Whether a Digimon can come to a screen with what the player has done until now.</summary>
    /// <param name="digimonScript">The one that places the Digimon of every screen.</param>
    /// <param name="screenScript">The one of the screen itself, which places some recruits.</param>
    /// <param name="isDigimon">The game has more than one ID for some Digimon.</param>
    /// <returns>Also true when neither script ever places it, because then nothing tells when it is there.</returns>
    public static bool IsAvailable(GameScript digimonScript, GameScript screenScript, int screen, Func<int, bool> isTriggerSet, Func<byte, bool> isDigimon)
    {
        return CanCome(isTriggerSet) || !CanCome(null);

        bool CanCome(Func<int, bool>? progress) => new PossibleSpawns(digimonScript, progress).GetDigimon(screen).Any(spawn => isDigimon(spawn.Digimon))
                                                   || new PossibleSpawns(screenScript, progress).CanPlace(isDigimon);
    }

    /// <returns>Whether anything that can happen on the screen puts this Digimon there. Only for the script of one screen.</returns>
    /// <remarks>A conversation can go back to an earlier question, so every place is only visited once.</remarks>
    public bool CanPlace(Func<byte, bool> isDigimon)
    {
        HashSet<int> visited = [];
        Stack<int> positions = new(script.GetSections().Select(section => section.Start));

        while (positions.TryPop(out int position))
        {
            if (!visited.Add(position))
            {
                continue;
            }

            if (script.ReadByte(position) == PLACE_DIGIMON && isDigimon(script.ReadByte(position + 1)))
            {
                return true;
            }

            foreach (int next in script.ReadByte(position) == GameScript.IF ? GetBranches(position, []) : script.GetNext(position))
            {
                positions.Push(next);
            }
        }

        return false;
    }

    /// <returns>The chance that the item is anywhere on the screen.</returns>
    public double GetItemChance(byte item) => script.FindSection(ENTER_SCREEN_SECTION) is { } start ? GetChance(start, [], position => IsItem(position, item)) : 0;

    /// <param name="keyIndex">Where the command that places a Digimon has the number to look for.</param>
    private List<(byte Key, IReadOnlyList<double> Chances, bool IsEnemy)> GetPlaced(int screen, int keyIndex)
    {
        if (script.FindSection(screen) is not { } start)
        {
            return [];
        }

        // Most hours of the day are the same for the script, so they are only followed once.
        List<ScriptCondition> timeConditions = FindCommands(start, GameScript.IF)
            .SelectMany(position => script.ReadIf(position).Conditions)
            .Where(condition => condition is { ChecksVariable: true, Variable: HOUR_VARIABLE })
            .ToList();
        List<string> periods = Enumerable.Range(0, HOURS_PER_DAY).Select(hour => string.Join(' ', timeConditions.Select(condition => condition.IsMet(_ => false, _ => (byte)hour)))).ToList();

        return FindCommands(start, PLACE_DIGIMON)
            .GroupBy(position => script.ReadByte(position + keyIndex))
            .Select(group => (
                group.Key,
                GetChances(group.Contains),
                group.Any(position => script.ReadByte(position + 3) == ENEMY)))
            .Select(placed => (placed.Key, (IReadOnlyList<double>)placed.Item2, placed.Item3))
            .Where(placed => placed.Item2.Any(chance => chance > 0))
            .ToList();

        List<double> GetChances(Func<int, bool> isFound)
        {
            Dictionary<string, double> chances = periods.Distinct().ToDictionary(
                period => period,
                period => GetChance(start, new Dictionary<byte, byte[]> { [HOUR_VARIABLE] = [(byte)periods.IndexOf(period)], [MINUTE_VARIABLE] = [MINUTE] }, isFound));

            return periods.Select(period => chances[period]).ToList();
        }
    }

    private bool IsItem(int position, byte item) => script.ReadByte(position) == SPAWN_ITEM && script.ReadByte(position + 1) == item;

    private IEnumerable<int> FindCommands(int start, byte command) => script.GetReachable(start).Where(position => script.ReadByte(position) == command);

    private double GetChance(int start, Dictionary<byte, byte[]> variables, Func<int, bool> isFound)
    {
        _found.Clear();
        _stepsLeft = MAXIMUM_STEPS;

        return Follow(start, variables, isFound);
    }

    /// <param name="variables">The ones that the script changed, with every value they can have. More than one is a random number.</param>
    /// <returns>The chance to come across it from here, for the progress with the highest one.</returns>
    private double Follow(int position, Dictionary<byte, byte[]> variables, Func<int, bool> isFound)
    {
        while (_stepsLeft-- > 0)
        {
            if (isFound(position))
            {
                return 1;
            }

            byte variable = script.ReadByte(position + 2);
            byte value = script.ReadByte(position + 3);

            switch (script.ReadByte(position))
            {
                case SET_VARIABLE:
                    variables = new Dictionary<byte, byte[]>(variables) { [variable] = [value] };
                    break;
                case ADD_TO_VARIABLE when variables.TryGetValue(variable, out byte[]? values):
                    variables = new Dictionary<byte, byte[]>(variables) { [variable] = values.Select(old => (byte)Math.Min(old + value, byte.MaxValue)).Distinct().ToArray() };
                    break;
                case STORE_RANDOM:
                    variables = new Dictionary<byte, byte[]>(variables) { [variable] = Enumerable.Range(0, value + 1).Select(number => (byte)number).ToArray() };
                    break;
                case GameScript.IF:
                    return FollowIf(position, variables, isFound);
            }

            List<int> next = script.GetNext(position).Distinct().ToList();

            if (next.Count != 1)
            {
                return next.Select(place => Follow(place, variables, isFound)).DefaultIfEmpty(0).Max();
            }

            position = next[0];
        }

        return 0;
    }

    private double FollowIf(int position, Dictionary<byte, byte[]> variables, Func<int, bool> isFound)
    {
        (int, string) key = (position, string.Join(' ', variables.OrderBy(variable => variable.Key).Select(variable => $"{variable.Key}:{string.Join(',', variable.Value)}")));

        if (_found.TryGetValue(key, out double known))
        {
            return known;
        }

        // Going around to the same place does not find anything new.
        _found[key] = 0;

        List<ScriptCondition> conditions = script.ReadIf(position).Conditions;
        byte? random = conditions.Where(condition => condition.ChecksVariable && variables.GetValueOrDefault(condition.Variable) is { Length: > 1 }).Select(condition => (byte?)condition.Variable).FirstOrDefault();

        if (random is not { } rolled)
        {
            return _found[key] = GetBranches(position, variables).Select(next => Follow(next, variables, isFound)).DefaultIfEmpty(0).Max();
        }

        // Values with the same result stay together, because the script can check the same number again.
        byte[] values = variables[rolled];

        return _found[key] = values
            .GroupBy(value => string.Join(' ', GetBranches(position, With([value]))))
            .Sum(group => (double)group.Count() / values.Length * GetBranches(position, With([group.First()])).Select(next => Follow(next, With([.. group]), isFound)).DefaultIfEmpty(0).Max());

        Dictionary<byte, byte[]> With(byte[] rolledValues) => new(variables) { [rolled] = rolledValues };
    }

    /// <returns>Every place where the script can go on after an "if".</returns>
    private List<int> GetBranches(int position, Dictionary<byte, byte[]> variables)
    {
        (List<ScriptCondition> conditions, int end) = script.ReadIf(position);
        List<int> branches = [];
        HashSet<bool> results = [false];

        foreach (ScriptCondition condition in conditions)
        {
            if (condition.IsJump)
            {
                if (results.Remove(condition.JumpsWhen))
                {
                    branches.Add(condition.Argument);
                }

                if (results.Count == 0)
                {
                    return branches;
                }

                continue;
            }

            bool[] outcomes = IsKnown(condition, variables) ? [condition.IsMet(isTriggerSet ?? (trigger => trigger == INTRO_IS_OVER), variable => variables[variable][0])!.Value] : [false, true];
            results = results.SelectMany(result => outcomes.Select(isMet => condition.Combine(result, isMet))).ToHashSet();
        }

        return [.. branches, end];
    }

    private bool IsKnown(ScriptCondition condition, Dictionary<byte, byte[]> variables) => condition.ChecksVariable
        ? variables.GetValueOrDefault(condition.Variable) is { Length: 1 }
        : condition.IsTrigger && (isTriggerSet != null || condition.Argument is INTRO_IS_OVER or INTRO_IS_IN_THE_HOUSE);
}