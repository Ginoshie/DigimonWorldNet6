using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using Domain;
using Shared.Enums;
using Shared.Extensions;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;

public sealed class FromInTrainingEvolutionCalculator : IEvolutionCalculator
{
    private const int MINIMUM_CRITERIA_MET = 3;

    private readonly FromInTrainingEvolutionMapper _fromInTrainingEvolutionMapper = new();
    private readonly FromInTrainingEvolutionScoreCalculator _fromInTrainingEvolutionScoreCalculator = new();

    public EvolutionResult DetermineEvolutionResult(EvolutionCalculationInput evolutionCalculationInput)
    {
        if (evolutionCalculationInput.EvolutionStage != EvolutionStage.InTraining)
        {
            throw new ArgumentException($"{evolutionCalculationInput.DigimonName} is not a {nameof(EvolutionStage.InTraining)} stage digimon.");
        }

        return DetermineEvolutionResult(evolutionCalculationInput, _fromInTrainingEvolutionMapper[evolutionCalculationInput.DigimonName].ToList());
    }

    /// <param name="evolutionCriteriaOfPossibleEvolutions">In the order in which the game checks them.</param>
    public EvolutionResult DetermineEvolutionResult(EvolutionCalculationInput evolutionCalculationInput, List<IEvolutionCriteria> evolutionCriteriaOfPossibleEvolutions)
    {
        GuardAgainstCorruptEvolutionCriteria(evolutionCriteriaOfPossibleEvolutions);

        int highestEvolutionScore = 0;
        EvolutionResult evolutionResult = EvolutionResult.None;

        foreach (IEvolutionCriteria evolutionCriteria in evolutionCriteriaOfPossibleEvolutions)
        {
            int evolutionScore = _fromInTrainingEvolutionScoreCalculator.CalculateEvolutionScore(evolutionCalculationInput, evolutionCriteria);

            if (evolutionScore < MINIMUM_CRITERIA_MET)
            {
                continue;
            }

            if (evolutionResult != EvolutionResult.None)
            {
                bool bestIsHistoric = Session.HistoricEvolutions.Contains(evolutionResult.ToDigimonType());
                bool nextIsHistoric = Session.HistoricEvolutions.Contains(evolutionCriteria.EvolutionResult.ToDigimonType());

                if (nextIsHistoric && !bestIsHistoric)
                {
                    continue;
                }

                // The game prefers a new evolution over a historic one by giving it an extra point.
                if (bestIsHistoric && !nextIsHistoric)
                {
                    evolutionScore++;
                }
            }

            if (evolutionScore <= highestEvolutionScore)
            {
                continue;
            }

            highestEvolutionScore = evolutionScore;
            evolutionResult = evolutionCriteria.EvolutionResult;
        }

        return evolutionResult;
    }

    private static void GuardAgainstCorruptEvolutionCriteria(IReadOnlyCollection<IEvolutionCriteria> evolutionCriteriaOfPossibleEvolutions)
    {
        IEnumerable<IEvolutionCriteria> corruptEvolutionOptions =
            evolutionCriteriaOfPossibleEvolutions.Where(evolutionCriteria => evolutionCriteria.EvolutionStage != EvolutionStage.Rookie);
        string formattedCorruptEvolutionOptions = string.Join(", ", corruptEvolutionOptions.Select(evolutionCriteria => evolutionCriteria.EvolutionResult));
        if (evolutionCriteriaOfPossibleEvolutions.Any(evolutionCriteria => evolutionCriteria.EvolutionStage != EvolutionStage.Rookie))
        {
            throw new ArgumentException(
                $"Evolution options are corrupt, all options should be {EvolutionStage.Rookie}; Corrupt evolution options: {formattedCorruptEvolutionOptions}");
        }
    }
}