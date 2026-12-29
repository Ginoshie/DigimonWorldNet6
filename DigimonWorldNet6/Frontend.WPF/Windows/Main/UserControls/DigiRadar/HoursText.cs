using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

public static class HoursText
{
    public const string ALL_DAY = "All day";

    private const int HOURS_PER_DAY = 24;

    /// <param name="hours">The hours from 0 to 23, lowest first.</param>
    /// <returns>A text like "19:00 - 7:00".</returns>
    public static string Create(IReadOnlyList<int> hours)
    {
        if (hours.Count == HOURS_PER_DAY)
        {
            return ALL_DAY;
        }

        return string.Join(", ", SplitPeriods(hours).Select(period => $"{period[0]}:00 - {(period[^1] + 1) % HOURS_PER_DAY}:00"));
    }

    /// <param name="hours">The hours from 0 to 23, lowest first.</param>
    /// <returns>The hours of every period without a gap, in the order of the clock. A period can go on after midnight.</returns>
    public static List<List<int>> SplitPeriods(IReadOnlyList<int> hours)
    {
        if (hours.Count == HOURS_PER_DAY)
        {
            return [hours.ToList()];
        }

        // A period starts at every hour that does not follow another one.
        return hours.Where(hour => !hours.Contains((hour + HOURS_PER_DAY - 1) % HOURS_PER_DAY))
            .Select(start => Enumerable.Range(start, HOURS_PER_DAY).Select(hour => hour % HOURS_PER_DAY).TakeWhile(hours.Contains).ToList())
            .ToList();
    }
}