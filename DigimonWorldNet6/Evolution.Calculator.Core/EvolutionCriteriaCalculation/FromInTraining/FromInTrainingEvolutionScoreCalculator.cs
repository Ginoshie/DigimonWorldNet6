using System;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;

public sealed class FromInTrainingEvolutionScoreCalculator
{
    private readonly CareMistakeCriteriaCalculator _careMistakeCriteriaCalculator = new();
    private readonly WeightCriteriaCalculator _weightCriteriaCalculator = new();
    private readonly BonusCriteriaCalculator _bonusCriteriaCalculator = new();

    /// <summary>
    /// The score of an InTraining → Rookie evolution is the number of criteria categories that are met (0 to 4).
    /// </summary>
    public int CalculateEvolutionScore(EvolutionCalculationInput input, IEvolutionCriteria evolutionCriteria)
    {
        bool[] criteriaMet =
        [
            HighestStatIsRequired(input.Hp, input.Mp, input.Off, input.Def, input.Speed, input.Brains, evolutionCriteria.Stats),
            _careMistakeCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.CareMistakes),
            _weightCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.Weight),
            _bonusCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.BonusCriteria)
        ];

        return criteriaMet.Count(isMet => isMet);
    }

    /// <summary>
    /// The stats of a Rookie are not minimums: the Digimon's highest stat has to be one of them.
    /// </summary>
    public static bool HighestStatIsRequired(int hp, int mp, int off, int def, int speed, int brains, MainCriteriaStats statsCriteria)
    {
        int[] required = [statsCriteria.Hp, statsCriteria.Mp, statsCriteria.Off, statsCriteria.Def, statsCriteria.Speed, statsCriteria.Brains];

        return required[GetHighestStatIndex(hp, mp, off, def, speed, brains)] > 0;
    }

    /// <returns>The position in the order HP, MP, offense, defense, speed, brains. Of equal stats, the game uses the last one.</returns>
    public static int GetHighestStatIndex(int hp, int mp, int off, int def, int speed, int brains)
    {
        int[] stats = [hp / 10, mp / 10, off, def, speed, brains];

        return Array.LastIndexOf(stats, stats.Max());
    }
}