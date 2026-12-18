using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;

public sealed class LiveEvolutionCriteria : IEvolutionCriteria
{
    public required EvolutionStage EvolutionStage { get; init; }

    public required EvolutionResult EvolutionResult { get; init; }

    public required MainCriteriaStats Stats { get; init; }

    public required MainCriteriaCareMistakes CareMistakes { get; init; }

    public required MainCriteriaWeight Weight { get; init; }

    public required BonusCriteria BonusCriteria { get; init; }
}