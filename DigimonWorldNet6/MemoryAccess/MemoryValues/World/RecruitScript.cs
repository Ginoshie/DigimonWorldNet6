namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Goes through everything that can happen on a screen, and finds the Digimon that can join the city there.
/// </summary>
/// <remarks>Every Digimon in the city has its own trigger, which the script sets when the Digimon joins.</remarks>
public sealed class RecruitScript(GameScript script)
{
    private const byte SET_TRIGGER = 0x1C;
    private const byte START_BATTLE = 0x66;
    private const int FIRST_TRIGGER = 200;

    // The triggers of the others mean something else. Between the first and the last one are 6 baby Digimon.
    private static readonly IReadOnlyList<byte> _recruitable = Enumerable.Range(3, 56).Where(digimon => digimon is not (15 or 16 or 29 or 30 or 43 or 44)).Select(digimon => (byte)digimon).ToList();

    public static int GetTrigger(byte digimon) => FIRST_TRIGGER + digimon;

    /// <summary>Whether it is one that never joins, or that has joined already.</summary>
    /// <param name="readName">Gives the name of a Digimon ID. The game has more than one ID for some Digimon.</param>
    public static bool IsInCity(string name, Func<byte, string> readName, Func<int, bool> isTriggerSet)
    {
        List<byte> digimon = _recruitable.Where(recruitable => readName(recruitable) == name).ToList();

        return digimon.Count == 0 || digimon.Any(recruitable => isTriggerSet(GetTrigger(recruitable)));
    }

    /// <returns>The Digimon IDs, and whether they start a battle in the same section as where they join.</returns>
    public List<(byte Digimon, bool Fights)> GetRecruits() => script.GetSections()
        .SelectMany(section => GetRecruits(section.Start))
        .GroupBy(recruit => recruit.Digimon)
        .Select(group => (group.Key, group.Any(recruit => recruit.Fights)))
        .OrderBy(recruit => recruit.Key)
        .ToList();

    private List<(byte Digimon, bool Fights)> GetRecruits(int start)
    {
        List<byte> recruits = [];
        bool hasBattle = false;

        foreach (int position in script.GetReachable(start))
        {
            if (script.ReadByte(position) == START_BATTLE)
            {
                hasBattle = true;
            }

            if (script.ReadByte(position) == SET_TRIGGER && script.ReadUInt16(position + 2) - FIRST_TRIGGER is var digimon && _recruitable.Any(recruitable => recruitable == digimon))
            {
                recruits.Add((byte)digimon);
            }
        }

        return recruits.Select(digimon => (digimon, hasBattle)).ToList();
    }
}