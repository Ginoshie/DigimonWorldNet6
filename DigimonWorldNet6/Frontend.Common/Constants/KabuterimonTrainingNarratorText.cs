namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>What Kabuterimon says, the same in every frontend where he is: the proud coach of the gym. The tooltips in <see cref="TrainingText"/> tell the same in plain words.</summary>
public static class KabuterimonTrainingNarratorText
{
    public const string INTRO_TEXT = INTRO + " Now let's get stronger!";

    /// <summary>For a page that does not know how tired the Digimon is, so it cannot warn.</summary>
    public const string INTRO_TEXT_WITH_EXTRA_COST = INTRO + " From 70 tiredness (80 in Vice), it costs 3 extra happiness and 3 discipline, so don't overdo it!";

    public const string KABUTERIMON_TEXT = "That's me! When I'm in the city, I help out in the gym. Trainings of HP, Defense and Speed then give 20% more.";
    public const string KUWAGAMON_TEXT = "Ah, my old rival! When Kuwagamon is in the city, trainings of MP, Offense and Brains give 20% more.\n\nI have to admit, that's good work.";
    public const string MANUAL_TEXT = "Muscles aren't everything, so bring a good book! While you carry a Training Manual, every training gives 10% more.";
    public const string UPGRADED_TEXT = "Start them young! When a Fresh or In-Training Digimon has trained here 10 times, this training gives 20% more.\n\nIn the US version, the upgrade of MP also counts for Brains. In Vice, Brains has its own.";

    private const string INTRO = "Welcome to the gym! Type a goal for a stat, and I'll count the trainings.\n\nYour Digimon gets more from green ones, and less from red ones.\n\nEvery training takes 1 hour and costs 1 happiness.";

    /// <summary>When the next training can cost extra.</summary>
    public static string GetTirednessWarning(int limit) => $"Easy there, your Digimon is getting tired!\n\nA training that ends at {limit} tiredness or more costs 3 extra happiness and 3 discipline.\n\nLet it rest first. Even the strongest need their sleep.";

    /// <summary>About a training of which the Digimon gets more or less.</summary>
    public static string GetTalent(string training, int percent) => percent > 0
        ? $"Look at that, a natural! Your Digimon gets {percent}% more from training {training}."
        : $"This one is hard work for your Digimon. It gets {-percent}% less from training {training}.\n\nDon't let that stop you!";
}