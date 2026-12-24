using System;
using System.Collections.Generic;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCalculation;
using Domain;
using Evolution.Calculator.Tests.Builder;
using NUnit.Framework;
using Shared;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shared.Services;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCalculation;

/// <summary>
/// Pins down engine rules that are easy to break or misread. Checked by running the evolution code of the original game and Vice.
/// </summary>
[TestFixture]
public sealed class EvolutionEngineBehaviorTests
{
    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        Session.HistoricEvolutions.Clear();
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void CalculateEvolutionResult_ShouldKeepLooking_WhenAnEvolutionScoresLowerThanTheBest(GameVariant variant)
    {
        // Arrange - enabled in order: Greymon 175, Centarumon 50, Tyrannomon 300 (original: 216 with Centarumon carried over)
        EvolutionCalculator sut = new SetupBuilder().WithVariant(variant).Build();
        EvolutionCalculationInput input = CreateAgumon(hp: 3000, mp: 3000, off: 300, def: 300, speed: 50, brains: 50, techniqueCount: 10);

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(EvolutionResult.Tyrannomon);
    }

    /// <summary>
    /// The example of the Digimon World Guide, section 2.1.7. The stat carry-over is the bug that Vice fixes.
    /// </summary>
    [TestCase(GameVariant.Original, EvolutionResult.Greymon)]
    [TestCase(GameVariant.Vice, EvolutionResult.Tyrannomon)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch, EvolutionResult.Tyrannomon)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch, EvolutionResult.Tyrannomon)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch, EvolutionResult.Tyrannomon)]
    public void CalculateEvolutionResult_ShouldCarryLowerScoresOverOnlyInOriginal_WhenFollowingTheGuideExample(GameVariant variant, EvolutionResult expected)
    {
        // Arrange
        EvolutionCalculator sut = new SetupBuilder().WithVariant(variant).Build();
        EvolutionCalculationInput input = CreateAgumon(hp: 1600, mp: 900, off: 160, def: 100, speed: 100, brains: 100, techniqueCount: 10);

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(expected);
    }

    [TestCase(DigimonName.None, EvolutionResult.Weregarurumon)]
    [TestCase(DigimonName.Weregarurumon, EvolutionResult.Weregarurumon)]
    [TestCase(DigimonName.Botamon, EvolutionResult.MegaSeadramon)]
    public void CalculateEvolutionResult_ShouldCheckBotamonInsteadOfWeregarurumon_InVice(DigimonName historicEvolution, EvolutionResult expected)
    {
        // Arrange - enabled in order: MegaSeadramon, then Weregarurumon with a higher score
        EvolutionCalculator sut = new SetupBuilder().WithVariant(GameVariant.Vice).WithHistoricEvolution(historicEvolution).Build();
        EvolutionCalculationInput input = new(DigimonName.Coelamon, 4997, 4990, 540, 863, 990, 850, 2, 34, -61, 52, 64, 14);

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(expected);
    }

    [TestCase(DigimonName.None, EvolutionResult.Panjyamon)]
    [TestCase(DigimonName.Panjyamon, EvolutionResult.Panjyamon)]
    [TestCase(DigimonName.Leomon, EvolutionResult.Drimogemon)]
    public void CalculateEvolutionResult_ShouldCheckLeomonInsteadOfPanjyamon_WithPanjyamonPatch(DigimonName historicEvolution, EvolutionResult expected)
    {
        // Arrange - enabled in order: Drimogemon, then Panjyamon with a higher score
        EvolutionCalculator sut = new SetupBuilder().WithVariant(GameVariant.Vice | GameVariant.PanjyamonPatch).WithHistoricEvolution(historicEvolution).Build();
        EvolutionCalculationInput input = new(DigimonName.Gabumon, 2070, 840, 125, 125, 185, 125, 6, 15, 56, 53, 87, 33);

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(expected);
    }

    // Biyomon scores 4 and Patamon 3; with equal scores the first in the list wins.
    [TestCase(null, 100, EvolutionResult.Biyomon)]
    [TestCase(DigimonName.Biyomon, 100, EvolutionResult.Patamon)]
    public void CalculateEvolutionResult_ShouldPreferNewRookie_WhenBetterOneIsHistoric(DigimonName? historicEvolution, int def, EvolutionResult expected)
    {
        // Arrange
        SetupBuilder setup = new();

        if (historicEvolution is not null)
        {
            setup.WithHistoricEvolution(historicEvolution.Value);
        }

        EvolutionCalculationInput input = new DigimonBuilder().WithDigimonType(DigimonName.Tokomon).WithDef(def).WithWeight(15).Build();

        // Act & Assert
        setup.Build().CalculateEvolutionResult(input).ShouldBe(expected);
    }

    [Test]
    public void CalculateEvolutionResult_ShouldReturnNone_WhenTanemonHasHighestOffenseAndWrongWeight()
    {
        // Arrange - the "Tanemon bug": only care mistakes and the precursor are met
        EvolutionCalculationInput input = new DigimonBuilder().WithDigimonType(DigimonName.Tanemon).WithOff(100).WithWeight(25).Build();

        // Act & Assert
        new SetupBuilder().Build().CalculateEvolutionResult(input).ShouldBe(EvolutionResult.None);
    }

    [Test]
    public void CalculateEvolutionResult_ShouldKeepHistoricEvolution_WhenItScoresHigherThanALaterNewOne()
    {
        // Arrange - enabled in order: Birdramon 200 (historic), Centarumon 100 (new)
        EvolutionCalculator sut = new SetupBuilder().WithHistoricEvolution(DigimonName.Birdramon).Build();
        EvolutionCalculationInput input = CreateAgumon(hp: 2000, mp: 3000, off: 50, def: 50, speed: 200, brains: 100, techniqueCount: 40, weight: 20);

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(EvolutionResult.Birdramon);
    }

    [Test]
    public void CalculateEvolutionResult_ShouldReturnNumemon_WhenRookieMeetsNothing()
    {
        // Arrange
        EvolutionCalculator sut = new SetupBuilder().Build();
        EvolutionCalculationInput input = new DigimonBuilder().WithDigimonType(DigimonName.Agumon).WithCareMistakes(99).WithWeight(99).Build();

        // Act & Assert
        sut.CalculateEvolutionResult(input).ShouldBe(EvolutionResult.Numemon);
    }

    [Test]
    public void EvolutionCalculationInput_ShouldThrow_WhenNoDigimonIsKnownYet()
    {
        // Act
        Action act = () => _ = new EvolutionCalculationInput(DigimonName.None, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        // Assert
        act.ShouldThrow<KeyNotFoundException>();
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void CalculateEvolutionResult_ShouldReturnNextStageOrNothing_ForEveryDigimonWithRandomStats(GameVariant variant)
    {
        // Arrange
        EvolutionCalculator sut = new SetupBuilder().WithVariant(variant).Build();
        Random random = new(1);

        foreach (DigimonName digimon in DigimonTypes.Get(variant))
        {
            EvolutionStage stage = EvolutionStageMapper.Get(digimon);

            for (int i = 0; i < 200; i++)
            {
                EvolutionCalculationInput input = new(digimon, random.Next(10000), random.Next(10000), random.Next(1000), random.Next(1000), random.Next(1000), random.Next(1000),
                    random.Next(30), random.Next(1, 100), random.Next(101), random.Next(101), random.Next(120), random.Next(57));

                // Act
                EvolutionResult result = sut.CalculateEvolutionResult(input);

                // Assert
                if (stage == EvolutionStage.Ultimate)
                {
                    result.ShouldBe(EvolutionResult.NotApplicable);
                }
                else if (result != EvolutionResult.None)
                {
                    EvolutionStageMapper.Get(result.ToDigimonType()).ShouldBe(stage + 1, $"{digimon} became {result}");
                }
            }
        }
    }

    private static EvolutionCalculationInput CreateAgumon(int hp, int mp, int off, int def, int speed, int brains, int techniqueCount, int weight = 30) =>
        new DigimonBuilder()
            .WithDigimonType(DigimonName.Agumon)
            .WithHp(hp)
            .WithMp(mp)
            .WithOff(off)
            .WithDef(def)
            .WithSpeed(speed)
            .WithBrains(brains)
            .WithWeight(weight)
            .WithHappiness(100)
            .WithDiscipline(100)
            .WithTechniqueCount(techniqueCount)
            .Build();

    private sealed class SetupBuilder
    {
        public SetupBuilder()
        {
            Session.HistoricEvolutions.Clear();
            UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        }

        public SetupBuilder WithVariant(GameVariant variant)
        {
            UserConfigurationManager.SetEvolutionCalculatorMode(variant);

            return this;
        }

        public SetupBuilder WithHistoricEvolution(DigimonName digimonName)
        {
            Session.HistoricEvolutions.Add(digimonName);

            return this;
        }

        public EvolutionCalculator Build() => EvolutionCalculator.Instance;
    }
}