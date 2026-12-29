namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>What Andromon says on the Digi-Map and the Digi-Radar: what to do first and what the page shows, and what the lines and areas on the map mean. The textbox has room for six lines.</summary>
public static class AndromonMapNarratorText
{
    public const string DIGI_MAP_TEXT = "The lines show where the Digimon with the same color walks.\n" +
                                        "\n" +
                                        "A Digimon charges at you when you enter the area in its color. The area doesn't move along with it.";
    public const string DIGI_MAP_NOT_CONNECTED_TEXT = "Connect to your emulator or choose a ROM to get started.\n" +
                                                      "\n" +
                                                      DIGI_MAP_SHOWS;
    public const string DIGI_MAP_NO_FILE_TEXT = "Use your emulator or choose a ROM to get started.\n" +
                                                "\n" +
                                                DIGI_MAP_SHOWS;
    public const string DIGI_MAP_NOT_FOUND_TEXT = "The ROM in your emulator can't be found.\n" +
                                                  "\n" +
                                                  "Choose the ROM yourself to continue.";
    public const string DIGI_MAP_CANNOT_OPEN_TEXT = "Your ROM can't be opened. It may have been moved, renamed or changed.\n" +

                                                    "\n" +
                                                    "Choose it again to continue.";
    public const string DIGI_MAP_WRONG_FILE_TEXT = "The Digi-Map needs the US version, with or without the Vice mod.";
    public const string DIGI_RADAR_TEXT = "A Digimon charges at you when you enter the area with the color of its name.\n" +

                                          "\n" +
                                          "Walk around the area to avoid a fight.";
    public const string DIGI_RADAR_NOT_CONNECTED_TEXT = "Connect to your emulator to get started.\n" +
                                                        "\n" +
                                                        "The Digi-Radar shows the items, recruits and enemies around you while you play.";

    private const string DIGI_MAP_SHOWS = "The Digi-Map shows the items, recruits and enemies on every screen in the game.";
}