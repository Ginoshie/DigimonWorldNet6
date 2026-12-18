using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;
using Evolution.Calculator.Tests.Builder;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCriteriaCalculation.FromInTraining;

[TestFixture]
public sealed class FromInTrainingEvolutionScoreCalculatorTests
{
    // Criteria: highest stat is offense, at most 2 care mistakes, weight 10 - 20, happiness 50.
    [TestCase(90, 0, 15, 100, 4)]
    [TestCase(10, 0, 15, 100, 3, TestName = "CalculateEvolutionScore_ShouldNotCountStats_WhenHighestStatIsNotRequired")]
    [TestCase(90, 3, 15, 100, 3, TestName = "CalculateEvolutionScore_ShouldNotCountCareMistakes_WhenThereAreTooMany")]
    [TestCase(90, 0, 21, 100, 3, TestName = "CalculateEvolutionScore_ShouldNotCountWeight_WhenItIsOutsideTheLimits")]
    [TestCase(90, 0, 15, 49, 3, TestName = "CalculateEvolutionScore_ShouldNotCountBonus_WhenItIsNotMet")]
    [TestCase(10, 3, 21, 49, 0)]
    public void CalculateEvolutionScore_ShouldCountCriteriaMet(int off, int careMistakes, int weight, int happiness, int expected)
    {
        // Arrange
        LiveEvolutionCriteria criteria = new()
        {
            EvolutionStage = EvolutionStage.Rookie,
            EvolutionResult = EvolutionResult.Agumon,
            Stats = new MainCriteriaStats(off: 1),
            CareMistakes = new MainCriteriaCareMistakes(2, true),
            Weight = new MainCriteriaWeight(15),
            BonusCriteria = new BonusCriteria(happiness: 50, techniqueCount: -1)
        };
        EvolutionCalculationInput input = new DigimonBuilder()
            .WithDigimonType(DigimonName.Koromon)
            .WithHp(500)
            .WithOff(off)
            .WithCareMistakes(careMistakes)
            .WithWeight(weight)
            .WithHappiness(happiness)
            .Build();

        // Act & Assert
        new FromInTrainingEvolutionScoreCalculator().CalculateEvolutionScore(input, criteria).ShouldBe(expected);
    }

    [TestCase(1000, 0, 99, 0, 0, 0, 0, TestName = "GetHighestStatIndex_ShouldDivideHpByTen")]
    [TestCase(1000, 0, 101, 0, 0, 0, 2, TestName = "GetHighestStatIndex_ShouldNotDivideOffense")]
    [TestCase(0, 1000, 99, 0, 0, 0, 1, TestName = "GetHighestStatIndex_ShouldDivideMpByTen")]
    [TestCase(0, 0, 0, 1, 0, 0, 3)]
    [TestCase(0, 0, 0, 0, 1, 0, 4)]
    [TestCase(0, 0, 0, 0, 0, 1, 5)]
    [TestCase(500, 0, 0, 50, 0, 0, 3, TestName = "GetHighestStatIndex_ShouldReturnLast_WhenStatsAreEqual")]
    public void GetHighestStatIndex_ShouldReturnPosition(int hp, int mp, int off, int def, int speed, int brains, int expected)
    {
        // Act & Assert
        FromInTrainingEvolutionScoreCalculator.GetHighestStatIndex(hp, mp, off, def, speed, brains).ShouldBe(expected);
    }

    [TestCase(100, true)]
    [TestCase(10, false)]
    public void HighestStatIsRequired_ShouldCheckOnlyTheHighestStat(int off, bool expected)
    {
        // Act & Assert
        FromInTrainingEvolutionScoreCalculator.HighestStatIsRequired(500, 0, off, 0, 0, 0, new MainCriteriaStats(off: 1)).ShouldBe(expected);
    }
}