namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>What Andromon says on the Digi-Radar: what to do first and what the page shows, and what the lines and areas on the map mean. The textbox has room for six lines.</summary>
public static class AndromonMapNarratorText
{
    public const string ROUTES_TEXT = "The lines show where the Digimon with the same color walks.\n" +
                                      "\n" +
                                      "A Digimon charges at you when you enter the area in its color. The area doesn't move along with it.";
    public const string NOT_CONNECTED_TEXT = "Connect to your emulator or choose a ROM to get started.\n" +
                                             "\n" +
                                             PAGE_SHOWS;
    public const string NO_FILE_TEXT = "Use your emulator or choose a ROM to get started.\n" +
                                       "\n" +
                                       PAGE_SHOWS;
    public const string NOT_FOUND_TEXT = "The ROM in your emulator can't be found.\n" +
                                         "\n" +
                                         "Choose the ROM yourself to continue.";
    public const string CANNOT_OPEN_TEXT = "Your ROM can't be opened. It may have been moved, renamed or changed.\n" +
                                           "\n" +
                                           "Choose it again to continue.";
    public const string WRONG_FILE_TEXT = "The Digi-Radar needs the US version, with or without the Vice mod.";

    private const string PAGE_SHOWS = "The Digi-Radar shows the items, recruits and enemies on every screen in the game.";
}