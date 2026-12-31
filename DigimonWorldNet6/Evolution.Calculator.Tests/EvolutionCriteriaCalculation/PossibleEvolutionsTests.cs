using System;
using System.Collections.Generic;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using Domain;
using Evolution.Calculator.Tests.Builder;
using NUnit.Framework;
using Shared;
using Shared.Enums;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCriteriaCalculation;

/// <summary>
/// Lists of evolutions that the normal game does not have, but a mod can.
/// </summary>
[TestFixture]
public sealed class PossibleEvolutionsTests
{
    [TearDown]
    public void TearDown() => Session.HistoricEvolutions.Clear();

    // Both score 3, so the first one wins, unless only that one was raised before: then the new one gets an extra point.
    [TestCase(false, false, EvolutionResult.Agumon)]
    [TestCase(true, false, EvolutionResult.Gabumon)]
    [TestCase(false, true, EvolutionResult.Agumon)]
    [TestCase(true, true, EvolutionResult.Agumon)]
    public void InTraining_ShouldOnlyPreferTheSecondOfTwoEqualEvolutions_WhenJustTheFirstIsHistoric(bool firstIsHistoric, bool secondIsHistoric, EvolutionResult expected)
    {
        // Arrange
        FromInTrainingEvolutionCalculator sut = new SetupBuilder()
            .WithHistoricEvolution(DigimonName.Agumon, firstIsHistoric)
            .WithHistoricEvolution(DigimonName.Gabumon, secondIsHistoric)
            .BuildInTraining();

        // Act
        EvolutionResult result = sut.DetermineEvolutionResult(CreateInput(DigimonName.Koromon), [CreateCriteria(EvolutionResult.Agumon, 0), CreateCriteria(EvolutionResult.Gabumon, 0)]);

        // Assert
        result.ShouldBe(expected);
    }

    [Test]
    public void InTraining_ShouldKeepAHistoricEvolution_WhenItScoresAPointMoreThanTheNewOne()
    {
        // Arrange - Agumon also meets the stats, because HP is the highest
        FromInTrainingEvolutionCalculator sut = new SetupBuilder().WithHistoricEvolution(DigimonName.Agumon, true).BuildInTraining();
        EvolutionCalculationInput input = new DigimonBuilder().WithDigimonType(DigimonName.Koromon).WithHp(1000).WithWeight(15).Build();

        // Act
        EvolutionResult result = sut.DetermineEvolutionResult(input, [CreateCriteria(EvolutionResult.Agumon, 10), CreateCriteria(EvolutionResult.Gabumon, 0)]);

        // Assert
        result.ShouldBe(EvolutionResult.Agumon);
    }

    [Test]
    public void InTraining_ShouldThrowWithTheWrongEvolutions_WhenNotAllAreRookies()
    {
        // Arrange
        FromInTrainingEvolutionCalculator sut = new SetupBuilder().BuildInTraining();

        // Act
        Action act = () => sut.DetermineEvolutionResult(CreateInput(DigimonName.Koromon), [CreateCriteria(EvolutionResult.Agumon, 0), CreateCriteria(EvolutionResult.Greymon, 0), CreateCriteria(EvolutionResult.Meramon, 0)]);

        // Assert
        act.ShouldThrow<ArgumentException>().Message.ShouldBe("Evolution options are corrupt, all options should be Rookie; Corrupt evolution options: Greymon, Meramon");
    }

    [Test]
    public void RookieOrChampion_ShouldThrowWithTheWrongEvolutions_WhenThereIsARookie()
    {
        // Arrange
        FromRookieOrChampionEvolutionCalculator sut = new SetupBuilder().BuildRookieOrChampion();

        // Act
        Action act = () => sut.DetermineEvolutionResult(CreateInput(DigimonName.Agumon), [CreateCriteria(EvolutionResult.Greymon, 0), CreateCriteria(EvolutionResult.Gabumon, 0), CreateCriteria(EvolutionResult.Betamon, 0)]);

        // Assert
        act.ShouldThrow<ArgumentException>().Message.ShouldBe("Evolution options are corrupt, all options should be either Champion or Ultimate; Corrupt evolution options: Gabumon, Betamon");
    }

    [Test]
    public void RookieOrChampion_ShouldThrow_WhenChampionsAndUltimatesAreMixed()
    {
        // Arrange
        FromRookieOrChampionEvolutionCalculator sut = new SetupBuilder().BuildRookieOrChampion();

        // Act
        Action act = () => sut.DetermineEvolutionResult(CreateInput(DigimonName.Agumon), [CreateCriteria(EvolutionResult.Greymon, 0), CreateCriteria(EvolutionResult.Andromon, 0)]);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    [Test]
    public void RookieOrChampion_ShouldReturnNone_WhenThereAreNoEvolutions()
    {
        // Arrange
        FromRookieOrChampionEvolutionCalculator sut = new SetupBuilder().BuildRookieOrChampion();

        // Act
        EvolutionResult result = sut.DetermineEvolutionResult(CreateInput(DigimonName.Agumon), []);

        // Assert
        result.ShouldBe(EvolutionResult.None);
    }

    private static EvolutionCalculationInput CreateInput(DigimonName digimon) => new DigimonBuilder().WithDigimonType(digimon).WithWeight(15).Build();

    /// <remarks>Everything except the stats is met.</remarks>
    private static LiveEvolutionCriteria CreateCriteria(EvolutionResult evolution, int hp) => new()
    {
        EvolutionStage = EvolutionStageMapper.Get(Enum.Parse<DigimonName>(evolution.ToString())),
        EvolutionResult = evolution,
        Stats = new MainCriteriaStats(hp: hp),
        CareMistakes = new MainCriteriaCareMistakes(0),
        Weight = new MainCriteriaWeight(15),
        BonusCriteria = new BonusCriteria()
    };

    private sealed class SetupBuilder
    {
        public SetupBuilder() => Session.HistoricEvolutions.Clear();

        public SetupBuilder WithHistoricEvolution(DigimonName digimon, bool isHistoric)
        {
            if (isHistoric)
            {
                Session.HistoricEvolutions.Add(digimon);
            }

            return this;
        }

        public FromInTrainingEvolutionCalculator BuildInTraining() => new();

        public FromRookieOrChampionEvolutionCalculator BuildRookieOrChampion() => new();
    }
}