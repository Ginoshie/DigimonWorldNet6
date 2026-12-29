using System.Text.RegularExpressions;

namespace MemoryAccess.Disc;

/// <summary>
/// The game has a separate screen for every version of a place: with and without a building, or before and after something happened.
/// The names of their files tell which ones belong together.
/// </summary>
public static partial class ScreenPlace
{
    // The two parts of File City have a version for every group of buildings. The first one also has the versions of the start and the end of the game.
    private const string FIRST_PART_OF_CITY = "TWNA";
    private const string SECOND_PART_OF_CITY = "TWNB";

    /// <param name="fileName">The name of the file of the screen, without the extension.</param>
    /// <returns>The same text for every version of a place.</returns>
    public static string Find(string fileName) => fileName switch
    {
        "TEND01" or "TEND02" or "TOPN01" => FIRST_PART_OF_CITY,
        _ when fileName.StartsWith(FIRST_PART_OF_CITY) => FIRST_PART_OF_CITY,
        _ when fileName.StartsWith(SECOND_PART_OF_CITY) => SECOND_PART_OF_CITY,
        // The Arena Lobby, empty and in use.
        "ROOM19" => "ROOM13",
        // These two are one place in Native Forest, and not a version of MAYO01.
        "MAYO01_2" or "MAYO02_2" => "MAYO01_2",
        // The other side of the ravine of MAYO04A, with its own picture and other ways out.
        "MAYO04B" => "MAYO04B",
        _ => VersionRegex().Replace(fileName, string.Empty)
    };

    /// <summary>The other versions end with a letter or another number, like GIAS06B and TUNN07_2.</summary>
    [GeneratedRegex(@"(?<=\d)([A-Z]|_\d)$")]
    private static partial Regex VersionRegex();
}