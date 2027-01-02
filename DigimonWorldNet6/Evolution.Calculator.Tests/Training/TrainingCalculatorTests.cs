using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Training;
using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shouldly;

namespace Evolution.Calculator.Tests.Training;

[TestFixture]
public sealed class TrainingCalculatorTests
{
    private static readonly TrainingInput _agumon = new(TrainingProfiles.Get(DigimonName.Agumon), EvolutionStage.Rookie, false, false, new HashSet<TrainingStation>(), false, FoodBoost.None, 0, false);

    [Test]
    public void Calculate_ShouldGiveTheNormalGains_WhenNothingIsUpgraded()
    {
        // Act
        List<StatGains> gains = Enum.GetValues<TrainingStation>().Select(station => TrainingCalculator.Calculate(station, _agumon).Gains).ToList();

        // Assert
        gains.ShouldBe(
        [
            new StatGains(Hp: 80, Offense: 2),
            new StatGains(Mp: 80, Defense: 2),
            new StatGains(Offense: 8, Speed: 2),
            new StatGains(Defense: 8, Brains: 2),
            new StatGains(Hp: 10, Speed: 8),
            new StatGains(Mp: 10, Brains: 8)
        ]);
    }

    [Test]
    public void Calculate_ShouldRoundDownLikeTheGame_WhenEverythingIsUpgraded()
    {
        // Arrange: 11/10 for the type and the stage, twice 6/5, and 11/10 for the manual is 1.91, of which the game keeps 1.9.
        TrainingInput input = _agumon with
        {
            Profile = TrainingProfiles.Get(DigimonName.Meramon), Stage = EvolutionStage.Champion, KuwagamonIsRecruited = true, HasTrainingManual = true, UpgradedStations = new HashSet<TrainingStation> { TrainingStation.Offense }
        };

        // Act & Assert
        TrainingCalculator.Calculate(TrainingStation.Offense, input).Gains.ShouldBe(new StatGains(Offense: 15, Speed: 3));
    }

    [TestCase(DigimonName.Agumon, EvolutionStage.InTraining, 72)]
    [TestCase(DigimonName.Agumon, EvolutionStage.Ultimate, 96)]
    [TestCase(DigimonName.Airdramon, EvolutionStage.Rookie, 72)]
    [TestCase(DigimonName.Betamon, EvolutionStage.Rookie, 88)]
    [TestCase(DigimonName.Numemon, EvolutionStage.Champion, 64)]
    public void Calculate_ShouldFollowTheTypeAndTheStage(DigimonName digimon, EvolutionStage stage, int expectedHp) =>
        TrainingCalculator.Calculate(TrainingStation.Hp, _agumon with { Profile = TrainingProfiles.Get(digimon), Stage = stage }).Gains.Hp.ShouldBe(expectedHp);

    [Test]
    public void Calculate_ShouldOnlyImproveTheTrainingsOfTheRecruit([Values] bool isKabuterimon)
    {
        // Arrange
        TrainingInput input = _agumon with { KabuterimonIsRecruited = isKabuterimon, KuwagamonIsRecruited = !isKabuterimon };

        // Act
        List<TrainingStation> improved = Enum.GetValues<TrainingStation>().Where(station => TrainingCalculator.Calculate(station, input).Gains != TrainingCalculator.Calculate(station, _agumon).Gains).ToList();
        TrainingStation[] expected = isKabuterimon
            ? new[] { TrainingStation.Hp, TrainingStation.Defense, TrainingStation.Speed }
            : new[] { TrainingStation.Mp, TrainingStation.Offense, TrainingStation.Brains };

        // Assert
        improved.ShouldBe(expected);
    }

    [TestCase(false, TrainingStation.Mp, 9)]
    [TestCase(false, TrainingStation.Brains, 8)]
    [TestCase(true, TrainingStation.Mp, 8)]
    [TestCase(true, TrainingStation.Brains, 9)]
    public void Calculate_ShouldUseTheUpgradeOfMpForBrains_WhenNotVice(bool isVice, TrainingStation upgraded, int expectedBrains) =>
        TrainingCalculator.Calculate(TrainingStation.Brains, _agumon with { IsVice = isVice, UpgradedStations = new HashSet<TrainingStation> { upgraded } }).Gains.Brains.ShouldBe(expectedBrains);

    [Test]
    public void Calculate_ShouldOnlyBoostTheStatsOfTheFood()
    {
        // Arrange
        TrainingInput carrot = _agumon with { Food = FoodBoost.All.Single(food => food.Name == "Supercarrot") };
        TrainingInput pine = _agumon with { Food = FoodBoost.All.Single(food => food.Name == "Digipine") };

        // Act & Assert
        TrainingCalculator.Calculate(TrainingStation.Mp, carrot).Gains.ShouldBe(new StatGains(Mp: 96, Defense: 2));
        TrainingCalculator.Calculate(TrainingStation.Hp, pine).Gains.ShouldBe(new StatGains(Hp: 120, Offense: 3));
    }

    [Test]
    public void Calculate_ShouldGiveOne_WhenTheDigimonIsCompletelyTired() =>
        TrainingCalculator.Calculate(TrainingStation.Speed, _agumon with { Tiredness = 100 }).Gains.ShouldBe(new StatGains(Hp: 1, Speed: 1));

    [TestCase(59, false, false)]
    [TestCase(60, false, true)]
    [TestCase(69, true, false)]
    [TestCase(70, true, true)]
    public void NextCanCostExtra_ShouldBeTrue_WhenATrainingOfHpReachesTheLimit(int tiredness, bool isVice, bool expected) => TrainingCalculator.NextCanCostExtra(tiredness, isVice).ShouldBe(expected);

    [Test]
    public void Profiles_ShouldHaveEveryDigimon() => DigimonTypes.AllDigimonTypes.ShouldAllBe(digimon => TrainingProfiles.Get(digimon.DigimonName) != null);
}