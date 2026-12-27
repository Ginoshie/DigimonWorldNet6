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

        // A period starts at every hour that does not follow another one. It can go on after midnight.
        return string.Join(", ", hours
            .Where(hour => !hours.Contains((hour + HOURS_PER_DAY - 1) % HOURS_PER_DAY))
            .Select(start => $"{start}:00 - {GetEnd(start)}:00"));

        int GetEnd(int hour)
        {
            while (hours.Contains(hour))
            {
                hour = (hour + 1) % HOURS_PER_DAY;
            }

            return hour;
        }
    }
}