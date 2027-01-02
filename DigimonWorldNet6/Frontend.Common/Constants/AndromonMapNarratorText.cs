namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>What Andromon says on the Digi-Radar: what to do first and what the page shows, and what the lines and areas on the map mean. He is a machine, and proud of his sensors. The textbox of the desktop app has room for six lines.</summary>
public static class AndromonMapNarratorText
{
    public const string ROUTES_TEXT = "Scan complete! The lines show where each Digimon walks.\n" +
                                      "\n" +
                                      "Enter the area in its color and it charges at you. That area never moves, I checked.";
    public const string NOT_CONNECTED_TEXT = "Andromon online! Connect to your emulator or choose a ROM.\n" +
                                             "\n" +
                                             PAGE_SHOWS;
    public const string NO_FILE_TEXT = "Connection stable! Use your emulator or choose a ROM.\n" +
                                       "\n" +
                                       PAGE_SHOWS;
    public const string NOT_FOUND_TEXT = "Hmm, my sensors can't find the ROM in your emulator.\n" +
                                         "\n" +
                                         "Choose the ROM yourself, and I'll do the rest.";
    public const string CANNOT_OPEN_TEXT = "Error! I can't open your ROM. Was it moved, renamed or changed?\n" +
                                           "\n" +
                                           "Choose it again to continue.";
    public const string WRONG_FILE_TEXT = "My circuits only understand the US version, with or without the Vice mod.";
    public const string HANDHELD_TEXT = "Andromon online! Give me your ROM, and I'll scan every screen in the game for items, recruits and enemies.\n" +
                                        "\n" +
                                        "Choose the same BIN or ISO file that you play in RetroArch. " + WRONG_FILE_TEXT;

    private const string PAGE_SHOWS = "Then I'll scan every screen in the game for items, recruits and enemies.";
}