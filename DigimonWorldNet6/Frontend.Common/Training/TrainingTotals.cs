using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Training;

namespace DigimonWorld.Frontend.Common.Training;

/// <summary>What all trainings of a plan take together, as the texts that the pages show.</summary>
public sealed record TrainingTotals(string Trainings, string Time, string Energy, string Tiredness, string Food)
{
    /// <param name="plan">How often to do every training.</param>
    /// <param name="energyCost">The energy of one training.</param>
    /// <param name="food">What the user gives for that energy.</param>
    public static TrainingTotals Create(IReadOnlyDictionary<TrainingStation, int> plan, int energyCost, FoodEnergy food, bool isVice)
    {
        int trainings = plan.Values.Sum();
        int energy = trainings * energyCost;
        int tiredness = plan.Sum(pair => pair.Value * TrainingCalculator.GetTiredness(pair.Key));

        // Every training takes one hour.
        return new TrainingTotals(
            trainings == 1 ? "1 training" : $"{trainings} trainings",
            $"{trainings}h",
            $"{energy} energy",
            $"{tiredness} tiredness ({FormatTimes((decimal)tiredness / TrainingCalculator.GetPenaltyTiredness(isVice))}x)",
            $"{(energy + food.Energy - 1) / food.Energy}x");
    }

    /// <param name="times">How many times the plan makes a rested Digimon tired.</param>
    /// <returns>With one decimal, as long as that matters.</returns>
    private static string FormatTimes(decimal times) => times.ToString(times < 10 ? "0.#" : "0", CultureInfo.InvariantCulture);
}