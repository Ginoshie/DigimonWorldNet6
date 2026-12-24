namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>
/// What the input fields of the evolution calculator mean.
/// </summary>
public static class CalculatorTooltip
{
    public const string DIGIMON = "The digimon type of your Digimon.";

    public const string HP = "The 'HP' stat value of your Digimon.";

    public const string MP = "The 'MP' stat value of your Digimon.";

    public const string OFFENSE = "The 'Off' stat value of your Digimon.";

    public const string DEFENSE = "The 'Def' stat value of your Digimon.";

    public const string SPEED = "The 'Speed' stat value of your Digimon.";

    public const string BRAINS = "The 'Brains' stat value of your Digimon.";

    public const string CARE_MISTAKES = "The care mistake count of your Digimon.\n\n" +
                                        "This number is reset upon evolution and death.\n\n" +
                                        "Care mistakes are:\n" +
                                        "- pooping on the ground\n" +
                                        "- not feeding, while energy level is below threshold, until the hunger timer runs out while not sleeping\n" +
                                        "- not sleeping until the sleeping timer runs out";

    public const string WEIGHT = "The weight value of your Digimon.";

    public const string HAPPINESS = "The happiness value of your Digimon.\n\n" +
                                    "A full blue bar with a red angry face icon is -100.\n" +
                                    "A blue slither but mostly full pink bar with a yellow smiling face icon is 0.\n" +
                                    "A full blue bar with yellow smiling face icon is 100.";

    public const string DISCIPLINE = "The discipline value of your Digimon.\n\n" +
                                     "A full blue bar with a blue face icon with sunglasses is 0.\n" +
                                     "A blue slither but mostly full pink bar with a yellow face icon with glasses is 50.\n" +
                                     "A full blue bar with yellow face icon with glasses icon is 100.";

    public const string BATTLES = "The battle count of your Digimon.\n\n" +
                                  "This number is reset upon evolution and death.";

    public const string TECHNIQUES = "The number of total known techniques.\n\n" +
                                     "You can find this in the 'Tech' of the Digimon window.\n\n" +
                                     "Count all the available techniques, not just those that your Digimon can use.";
}
