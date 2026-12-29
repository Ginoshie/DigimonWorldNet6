using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>
/// The positions of the places in areas where the doors alone do not give a clear overview, after the map that players made of the island.
/// </summary>
public static class AreaGrid
{
    private const string EMPTY = "-";

    // One line for each row, with the file names of the places.
    private static readonly Dictionary<string, string[]> _areas = new()
    {
        ["Native Forest"] =
        [
            "- MAYO01_2 MAYO00 MAYO08",
            "MAYO10 MAYO01 MAYO02 -",
            "MAYO06 MAYO03 MAYO04 MAYO04B",
            "- - - MAYO05"
        ],
        ["Tropical Jungle"] =
        [
            "- TROP02 TROP03 -",
            "TROP00 TROP01 TROP04 -",
            "- - TROP05 TROP06"
        ],
        ["Great Canyon"] =
        [
            "- - GCAN10 -",
            "- GCAN04 GCAN03 GCAN06",
            "- GCAN02 GCAN08 GCAN07",
            "GCAN01 GCAN09 GCAN11 -"
        ],
        ["Drill Tunnel"] =
        [
            "- TUNN01 MAYO11 - TUNN08 -",
            "TUNN04 TUNN02 TUNN05 TUNN06 TUNN07 TUNN10",
            "- TUNN03 - - TUNN09 -",
            "LEOM01 LEOM02 - - - -"
        ],
        ["Grey Lord's Mansion"] =
        [
            "YAKA12 YAKA14 YAKA15 YAKA16 YAKA02",
            "YAKA26 YAKA13 YAKA11 YAKA24 -",
            "CHKA01 YAKA25 YAKA17 YAKA23 -",
            "YAKA22 YAKA18 SAIB02 SAIB01 SAIB03"
        ],
        ["Gear Savanna"] =
        [
            "- GIAS02 GIAS03 GIAS08 -",
            "GIAS06 GIAS01 GIAS04 GIAS09 GIAS07",
            "- GIAS00 - - GIAS05"
        ],
        ["Mt. Panorama"] =
        [
            "- MIHA01 MIHA06",
            "MIHA02 MIHA03 MIHA05",
            "MIHA04 MIHA00 -"
        ],
        ["Ancient Region"] =
        [
            "KODA07 KODA06 - - -",
            "KODA08 KODA05 - - -",
            "- KODA04 KODA03 KODA02 -",
            "- - - KODA01 KODA00"
        ],
        ["Freezeland"] =
        [
            "- FRZL18 FRZL08 - FRZL17 ROOM20",
            "FRZL05 FRZL07 FRZL06 FRZL12 FRZL15 -",
            "FRZL04 FRZL03 - FRZL13 FRZL14 -",
            "- FRZL02 FRZL01 FRZL16 OGRE10 OGRE11"
        ],
        ["Ice Sanctuary"] =
        [
            "ICSA03 - ICSA05 ICSA06",
            "ICSA02 - ICSA04 ICSA08",
            "ICSA01 ICSA07 - -"
        ],
        ["Toy Town"] =
        [
            "- OMOC08 -",
            "- OMOC07 -",
            "- OMOC06 -",
            "- OMOC05 -",
            "- OMOC04 -",
            "OMOC02 OMOC01 OMOC03"
        ],
        ["Factorial Town"] =
        [
            "- - - - FACT10",
            "- FACT11 FACT06 FACT08 FACT07",
            "FACT01 FACT02 FACT03 FACT04 FACT09",
            "- - FACT05 - -"
        ],
        ["File City"] =
        [
            "ROOM02 ROOM12 ROOM14 ROOM07",
            "ROOM10 TWNA TRAI00 ROOM06",
            "ROOM11 ROOM08 TWNB ROOM05",
            "- ROOM04 ROOM13 ROOM20"
        ],
        ["Mt. Infinity"] =
        [
            "MGEN98 MGEN99 MGEN14 MGEN15 MGEN16",
            "MGEN10 MGEN09 MGEN08 MGEN07 MGEN06",
            "MGEN01 MGEN02 MGEN03 MGEN04 MGEN05"
        ]
    };

    /// <returns>The positions in the order of the places. Null when the doors have to decide, also when a mod has other places in this area.</returns>
    public static IReadOnlyList<(int Column, int Row)>? Find(string? area, IReadOnlyList<string> places)
    {
        if (area == null || !_areas.TryGetValue(area, out string[]? rows))
        {
            return null;
        }

        Dictionary<string, (int Column, int Row)> positions = rows
            .SelectMany((line, row) => line.Split(' ').Select((place, column) => (Place: place, Column: column, Row: row)))
            .Where(cell => cell.Place != EMPTY)
            .ToDictionary(cell => cell.Place, cell => (cell.Column, cell.Row), StringComparer.Ordinal);

        return places.All(positions.ContainsKey) ? places.Select(place => positions[place]).ToList() : null;
    }
}