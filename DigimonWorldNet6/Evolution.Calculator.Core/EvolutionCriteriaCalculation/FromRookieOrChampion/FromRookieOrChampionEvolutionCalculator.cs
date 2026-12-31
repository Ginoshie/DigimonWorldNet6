using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using Domain;
using Shared.Enums;
using Shared.Extensions;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;

public sealed class FromRookieOrChampionEvolutionCalculator : IEvolutionCalculator
{
    private readonly FromRookieOrChampionEvolutionMapper _fromRookieOrChampionEvolutionMapper = new();
    private readonly FromRookieOrChampionEvolutionScoreCalculator _fromRookieOrChampionEvolutionScoreCalculator = new();
    private readonly StatsCriteriaCalculator _statsMainCriteriaCalculator = new();
    private readonly CareMistakeCriteriaCalculator _careMistakesMainCriteriaCalculator = new();
    private readonly WeightCriteriaCalculator _weightMainCriteriaCalculator = new();
    private readonly BonusCriteriaCalculator _bonusCriteriaCalculator = new();

    public EvolutionResult DetermineEvolutionResult(EvolutionCalculationInput input)
    {
        if (input.EvolutionStage is not (EvolutionStage.Rookie or EvolutionStage.Champion))
        {
            throw new ArgumentException($"{input.DigimonName} is not a {nameof(EvolutionStage.Rookie)} or {nameof(EvolutionStage.Champion)} stage digimon.");
        }

        return DetermineEvolutionResult(input, _fromRookieOrChampionEvolutionMapper.GetEvolutionCriteria(input.DigimonName));
    }

    /// <param name="evolutionCriteriaOfPossibleEvolutions">In the order in which the game checks them.</param>
    public EvolutionResult DetermineEvolutionResult(EvolutionCalculationInput input, List<IEvolutionCriteria> evolutionCriteriaOfPossibleEvolutions)
    {
        GuardAgainstCorruptEvolutionCriteria(evolutionCriteriaOfPossibleEvolutions);

        int highestEvolutionScore = 0;
        int carriedOverStatTotal = 0;
        int carriedOverStatCount = 0;
        EvolutionResult evolutionResult = EvolutionResult.None;

        foreach (IEvolutionCriteria evolutionCriteria in evolutionCriteriaOfPossibleEvolutions)
        {
            if (!EvolutionEnabled(input, evolutionCriteria) ||
                (ValidEvolutionResult(evolutionResult) &&
                 CurrentBestEnabledEvolutionIsNewEvolution(evolutionResult.ToDigimonType()) &&
                 NextEvolutionIsHistoricEvolution(evolutionCriteria.EvolutionResult.ToDigimonType())))
            {
                continue;
            }

            EvolutionScoreCalculationResult evolutionScoreCalculationResult = _fromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(input, evolutionCriteria.Stats, carriedOverStatTotal, carriedOverStatCount);

            if (evolutionScoreCalculationResult.EvolutionScore <= highestEvolutionScore)
            {
                // The original game does not clear its counters here, so the next evolution's score includes them.
                carriedOverStatTotal = evolutionScoreCalculationResult.EvolutionScore;
                carriedOverStatCount = evolutionScoreCalculationResult.StatCount;
                continue;
            }

            highestEvolutionScore = evolutionScoreCalculationResult.EvolutionScore;
            carriedOverStatTotal = 0;
            carriedOverStatCount = 0;
            evolutionResult = evolutionCriteria.EvolutionResult;
        }

        if (evolutionCriteriaOfPossibleEvolutions.FirstOrDefault()?.EvolutionStage == EvolutionStage.Champion && evolutionResult == EvolutionResult.None)
        {
            evolutionResult = EvolutionResult.Numemon;
        }

        return evolutionResult;
    }

    private void GuardAgainstCorruptEvolutionCriteria(List<IEvolutionCriteria> evolutionCriteriaOfPossibleEvolutions)
    {
        if (evolutionCriteriaOfPossibleEvolutions.All(evolutionCriteria => evolutionCriteria.EvolutionStage == EvolutionStage.Champion) ||
            evolutionCriteriaOfPossibleEvolutions.All(evolutionCriteria => evolutionCriteria.EvolutionStage == EvolutionStage.Ultimate))
        {
            return;
        }

        IEnumerable<IEvolutionCriteria> corruptEvolutionOptions = evolutionCriteriaOfPossibleEvolutions.Where(evolutionCriteria => evolutionCriteria.EvolutionStage is not (EvolutionStage.Champion or EvolutionStage.Ultimate));
        string formattedCorruptEvolutionOptions = string.Join(", ", corruptEvolutionOptions.Select(evolutionCriteria => evolutionCriteria.EvolutionResult));

        throw new ArgumentException($"Evolution options are corrupt, all options should be either {EvolutionStage.Champion} or {EvolutionStage.Ultimate}; Corrupt evolution options: {formattedCorruptEvolutionOptions}");
    }

    private bool EvolutionEnabled(EvolutionCalculationInput input, IEvolutionCriteria evolutionCriteria)
    {
        int criteriaMetCount = 0;

        if (_statsMainCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.Stats))
        {
            criteriaMetCount++;
        }

        if (_careMistakesMainCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.CareMistakes))
        {
            criteriaMetCount++;
        }

        if (_weightMainCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.Weight))
        {
            criteriaMetCount++;
        }

        if (_bonusCriteriaCalculator.CriteriaIsMet(input, evolutionCriteria.BonusCriteria))
        {
            criteriaMetCount++;
        }

        return criteriaMetCount >= 3;
    }

    private bool ValidEvolutionResult(EvolutionResult evolutionResult) => evolutionResult != EvolutionResult.None;

    private bool CurrentBestEnabledEvolutionIsNewEvolution(DigimonName digimonName) => !Session.HistoricEvolutions.Contains(digimonName);
    private bool NextEvolutionIsHistoricEvolution(DigimonName digimonName) => Session.HistoricEvolutions.Contains(GetDigimonCheckedByGame(digimonName));

    /// <summary>
    /// Vice keeps the requirements of these Digimon in the entries of other Digimon, and mistakenly also checks whether that other Digimon was raised before.
    /// </summary>
    private static DigimonName GetDigimonCheckedByGame(DigimonName digimonName) => digimonName switch
    {
        DigimonName.Weregarurumon => DigimonName.Botamon,
        DigimonName.Panjyamon => DigimonName.Leomon,
        DigimonName.Gigadramon => DigimonName.Punimon,
        DigimonName.MetalEtemon => DigimonName.Poyomon,
        _ => digimonName
    };
}