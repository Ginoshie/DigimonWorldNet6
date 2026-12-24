using Shared.Enums;

namespace Shared.Extensions;

public static class EvolutionStageExtensions
{
    /// <summary>The evolution age in hours at which a Digimon can evolve. Null for an Ultimate, which does not evolve by age.</summary>
    public static int? HoursUntilEvolution(this EvolutionStage stage) => stage switch
    {
        EvolutionStage.Fresh => 6,
        EvolutionStage.InTraining => 24,
        EvolutionStage.Rookie => 72,
        EvolutionStage.Champion => 144,
        _ => null
    };
}
