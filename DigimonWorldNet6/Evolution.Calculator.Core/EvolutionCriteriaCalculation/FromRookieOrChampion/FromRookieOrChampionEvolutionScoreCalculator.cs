using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;

public sealed class FromRookieOrChampionEvolutionScoreCalculator
{
    public EvolutionScoreCalculationResult CalculateEvolutionScore(EvolutionCalculationInput evolutionCalculationInput, MainCriteriaStats statsCriteria, int carriedOverStatTotal, int carriedOverStatCount) =>
        CalculateEvolutionScore(
            evolutionCalculationInput.Hp, evolutionCalculationInput.Mp, evolutionCalculationInput.Off, evolutionCalculationInput.Def, evolutionCalculationInput.Speed, evolutionCalculationInput.Brains,
            statsCriteria, carriedOverStatTotal, carriedOverStatCount,
            useCarriedOverStats: UserConfigurationManager.EvolutionCalculatorConfig.GameVariant == GameVariant.Original);

    /// <summary>
    /// Calculates the evolution score for a single evolution given raw user stats and criteria.
    /// </summary>
    public static EvolutionScoreCalculationResult CalculateEvolutionScore(
        int userHp, int userMp, int userOff, int userDef, int userSpeed, int userBrains,
        MainCriteriaStats statsCriteria, int carriedOverStatTotal, int carriedOverStatCount, bool useCarriedOverStats)
    {
        if (!useCarriedOverStats)
        {
            carriedOverStatTotal = 0;
            carriedOverStatCount = 0;
        }

        int evolutionStatsTotal = 0;
        int evolutionStatCountTotal = 0;

        if (statsCriteria.Hp > 0)
        {
            evolutionStatsTotal += userHp / 10;
            evolutionStatCountTotal++;
        }

        if (statsCriteria.Mp > 0)
        {
            evolutionStatsTotal += userMp / 10;
            evolutionStatCountTotal++;
        }

        if (statsCriteria.Off > 0)
        {
            evolutionStatsTotal += userOff;
            evolutionStatCountTotal++;
        }

        if (statsCriteria.Def > 0)
        {
            evolutionStatsTotal += userDef;
            evolutionStatCountTotal++;
        }

        if (statsCriteria.Speed > 0)
        {
            evolutionStatsTotal += userSpeed;
            evolutionStatCountTotal++;
        }

        if (statsCriteria.Brains > 0)
        {
            evolutionStatsTotal += userBrains;
            evolutionStatCountTotal++;
        }

        int totalCount = evolutionStatCountTotal + carriedOverStatCount;
        return new EvolutionScoreCalculationResult
        {
            EvolutionScore = totalCount > 0 ? (evolutionStatsTotal + carriedOverStatTotal) / totalCount : 0,
            StatTotal = carriedOverStatTotal + evolutionStatsTotal,
            StatCount = carriedOverStatCount + evolutionStatCountTotal
        };
    }
}