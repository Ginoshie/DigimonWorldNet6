using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper.UserControls;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.EvoTreeHelper;

[TestFixture]
public sealed class CriteriaColumnViewModelTests
{
    [TestCase(DigimonName.Koromon)]
    [TestCase(DigimonName.Tanemon)]
    [TestCase(DigimonName.Tokomon)]
    [TestCase(DigimonName.Tsunomon)]
    public void IsEnabledAndScore_ShouldAgreeWithCalculator_ForInTrainingDigimon(DigimonName digimon)
    {
        // Arrange
        Random random = new(1);
        List<IEvolutionCriteria> criteria = EvolutionPathProvider.GetEvolutionCriteria(digimon);

        for (int i = 0; i < 1000; i++)
        {
            int hp = random.Next(1, 100) * 10, mp = random.Next(1, 100) * 10;
            int off = random.Next(1, 100), def = random.Next(1, 100), speed = random.Next(1, 100), brains = random.Next(1, 100);
            int weight = random.Next(5, 30);

            // Act
            CriteriaColumnViewModel? best = criteria
                .Select(c => new CriteriaColumnViewModel(digimon, "", "", c, hp, mp, off, def, speed, brains, weight, 0, 0, 0, 0, 0))
                .Where(column => column.IsEnabled)
                .MaxBy(column => column.EvolutionScore);

            // Assert
            EvolutionResult expected = ServiceRelay.CalculateEvolutionResult(new EvolutionCalculationInput(digimon, hp, mp, off, def, speed, brains, 0, weight, 0, 0, 0, 0));
            (best?.Criteria.EvolutionResult ?? EvolutionResult.None).ShouldBe(expected, $"hp {hp}, mp {mp}, off {off}, def {def}, speed {speed}, brains {brains}");
        }
    }
}