namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>The texts and tooltips of the page Training, for every frontend.</summary>
public static class TrainingText
{
    public const string TITLE = "Training";
    public const string GREEN_GYM = "Green Gym";
    public const string UPGRADES = "Upgrades";
    public const string CONDITION = "Condition";
    public const string MOVE_LEARNING = "Move learning";

    public const string OFFENSE = "Offense";
    public const string DEFENSE = "Defense";
    public const string GIVES = "Gives";
    public const string EXTRA = "Extra";
    public const string NOW = "Now";
    public const string GOAL = "Goal";
    public const string TRAININGS = "Trainings";
    public const string TIREDNESS = "Tiredness";
    public const string UPGRADED = "Upgraded";
    public const string TOTAL = "Total";
    public const string FOOD = "Food";
    public const string ENERGY = "Energy";
    public const string NEXT_MOVE = "Next move";
    public const string KNOWN_MOVES = "Known moves";
    public const string KABUTERIMON = "Kabuterimon";
    public const string KUWAGAMON = "Kuwagamon";
    public const string TRAINING_MANUAL = "Training Manual";
    public const string GYM_BONUS = "+20%";
    public const string MANUAL_BONUS = "+10%";

    public const string DIGIMON_TOOLTIP = "The Digimon you train. Its type and stage decide how much it gets from a training.";
    public const string KABUTERIMON_TOOLTIP = "When Kabuterimon is in the city, trainings of HP, Defense and Speed give 20% more.";
    public const string KUWAGAMON_TOOLTIP = "When Kuwagamon is in the city, trainings of MP, Offense and Brains give 20% more.";
    public const string MANUAL_TOOLTIP = "While you carry a Training Manual, every training gives 10% more.";
    public const string FOOD_TOOLTIP = "This food makes trainings better for 6 hours:\n\nSupercarrot: MP, Offense and Brains +20%\nHawk Radish: HP, Defense and Speed +20%\nDigipine: everything +50%";
    public const string UPGRADED_TOOLTIP = "This training gives 20% more after a Fresh or In-Training Digimon trained here 10 times.\n\nIn the US version, the upgrade of MP also counts for Brains. In Vice, Brains has its own.";
    public const string TIREDNESS_GAIN_TOOLTIP = "How much more tired your Digimon is after this training.\n\n" + EXTRA_COST;
    public const string TIREDNESS_TOOLTIP = "From 70 on (80 in Vice), your Digimon is tired, and every training costs 3 extra happiness and 3 discipline. The game itself only shows it from 80 on.\n\nAt 100, every training gives only 1.";
    public const string ENERGY_TOOLTIP = "The energy of your Digimon, and what one training costs together with what it uses in that hour.\n\nThe cost is the same for every training, but not for every Digimon.";
    public const string MOVE_TOOLTIP = "The next move your Digimon can learn from training Brains, with the chance to learn it at the next number of Brains.";
    public const string BRAINS_TOOLTIP = "How high Brains must be for the next chance to learn a move, and how many trainings of Brains that takes without a Bonus Try.";

    public const string KNOWN_MOVES_TOOLTIP = "The moves your Digimon already knows. They decide which move it learns next.";
    public const string KNOWN_MOVES_HINT = "Tick the moves your Digimon knows. These are the ones it can learn from training Brains.";
    public const string KNOWN_MOVES_LIVE_HINT = "The moves your Digimon knows, from the game. These are the ones it can learn from training Brains.";

    public const string GAIN_TOOLTIP = "What one training gives for this stat.";
    public const string EXTRA_TOOLTIP = "What one training also gives for another stat.";
    public const string CURRENT_HINT = "The stat of your Digimon now.";
    public const string GOAL_HINT = "The stat you want to reach. Leave it at 0 when it does not matter.";
    public const string CURRENT_TOOLTIP = CURRENT_HINT + "\n\nAllowed range 0–9999 for HP and MP, 0–999 for the others.";
    public const string GOAL_TOOLTIP = GOAL_HINT + "\n\nAllowed range 0–9999 for HP and MP, 0–999 for the others.";
    public const string TRAININGS_TOOLTIP = "How often to do this training to reach all your goals.\n\nWhat other trainings give extra for this stat is counted too.";
    public const string TOTAL_TOOLTIP = "For all your goals together, with the gains your Digimon has now. Every training takes 1 hour.";
    public const string TOTAL_ENERGY_TOOLTIP = "The energy that all these trainings cost together.";
    public const string TOTAL_TIREDNESS_TOOLTIP = "How tired all these trainings make your Digimon together. The number behind it is how many times that makes it tired, from 0 to 70 (80 in Vice), so let it rest in between.";
    public const string TOTAL_FOOD_TOOLTIP = "How much of this food gives the energy for all these trainings.\n\nThe number behind a food is its energy. Your Digimon gets 40% more from its favorite food, which is not counted.";

    public const string COLORS = "Your Digimon gets more from a green training, and less from a red one.";
    public const string EXTRA_COST = "From 70 tiredness (80 in Vice), every training costs 3 extra happiness and 3 discipline.";

    public static string GetCurrentTitle(string stat) => $"{stat} now";

    public static string GetGoalTitle(string stat) => $"{stat} goal";

    public static string GetTalent(string training, int percent) => percent switch
    {
        > 0 => $"Your Digimon gets {percent}% more from training {training}.",
        < 0 => $"Your Digimon gets {-percent}% less from training {training}.",
        _ => $"Your Digimon gets the normal amount from training {training}."
    };
}