namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>Gabumon is shy, but happy to help. His fur comes from Garurumon.</summary>
public static class GabumonEvoTreeHelperNarratorText
{
    public const string EMULATOR_NOT_CONNECTED_TEXT = "Oh, h-hi there!\n" +
                                                   "\n" +
                                                   "I can't see your Digimon until you connect to your emulator, so I'll be the example. Just don't stare at my fur, please. It's borrowed from Garurumon!";
    public const string EMULATOR_CONNECTED_TEXT = "Oh, h-hi there!\n" +
                                                "\n" +
                                                "These are the Digimon yours can become. The green score shows which one it will be, and green criteria are already met. I'm cheering for you both!";

    public const string HANDHELD_NOT_CONNECTED_TEXT = "Oh, h-hi! These are the Digimon I can become. I'm the example until you connect to your game, so don't stare, please!\n" +
                                                      "\n" +
                                                      HANDHELD_SPECIAL_TEXT;
    public const string HANDHELD_CONNECTED_TEXT = "Oh, h-hi! These are the Digimon yours can become. Go to Evolution Criteria to see which one it will be.\n" +
                                                  "\n" +
                                                  HANDHELD_SPECIAL_TEXT;

    private const string HANDHELD_SPECIAL_TEXT = "Curious about a special evolution? Tap its picture on the right, and I'll tell you how to get it!";
}