using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromFresh;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shared.Services;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;

/// <summary>
/// Provides the evolutions of a Digimon in the active game variant, taken from the evolution engine
/// so the tree always shows the same paths, in the same order, as the calculator uses.
/// </summary>
public static class EvolutionPathProvider
{
    private static readonly FromFreshEvolutionMapper _fromFreshEvolutionMapper = new();
    private static readonly FromInTrainingEvolutionMapper _fromInTrainingEvolutionMapper = new();
    private static readonly FromRookieOrChampionEvolutionMapper _fromRookieOrChampionEvolutionMapper = new();

    public static List<IEvolutionCriteria> GetEvolutionCriteria(DigimonName digimon)
    {
        if (!DigimonTypes.Get(UserConfigurationManager.EvolutionCalculatorConfig.GameVariant).Contains(digimon))
        {
            return [];
        }

        return digimon.EvolutionStage() switch
        {
            EvolutionStage.Fresh => [_fromFreshEvolutionMapper[digimon]],
            EvolutionStage.InTraining => _fromInTrainingEvolutionMapper[digimon].ToList(),
            EvolutionStage.Rookie or EvolutionStage.Champion => _fromRookieOrChampionEvolutionMapper.GetEvolutionCriteria(digimon),
            _ => []
        };
    }
}