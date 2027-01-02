using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.Common.Training;

/// <summary>The next move that a Digimon can learn from training its brains, as the texts that the pages show.</summary>
/// <param name="Move">"None" when there is nothing left to learn, or Brains is at the maximum.</param>
/// <param name="Brains">The Brains that the Digimon has, and how high it must be for the next chance, with the trainings that takes.</param>
public sealed record MoveLearning(string Move, string Chance, string Brains)
{
    public const string UNKNOWN = "-";
    public const string NO_MOVE = "None";

    public string MoveWithChance => Chance == UNKNOWN ? Move : $"{Move} ({Chance})";

    /// <param name="move">Null when there is nothing left to learn.</param>
    /// <param name="brains">What the Digimon has now.</param>
    /// <param name="gain">What one training of brains gives.</param>
    public static MoveLearning Create(TrainingMove? move, int brains, int gain)
    {
        if (move == null || BrainTraining.FindNextThreshold(brains) is not { } threshold)
        {
            return new MoveLearning(NO_MOVE, UNKNOWN, UNKNOWN);
        }

        int trainings = (threshold - brains + gain - 1) / gain;

        return new MoveLearning(move.Name, $"{move.Chance}%", $"{brains}/{threshold} ({trainings} {(trainings == 1 ? "training" : "trainings")})");
    }
}