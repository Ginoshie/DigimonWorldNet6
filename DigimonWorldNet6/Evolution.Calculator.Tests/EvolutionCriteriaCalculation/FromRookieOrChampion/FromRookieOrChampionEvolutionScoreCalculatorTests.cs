using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using NUnit.Framework;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCriteriaCalculation.FromRookieOrChampion;

[TestFixture]
public sealed class FromRookieOrChampionEvolutionScoreCalculatorTests
{
    // ─── CalculateEvolutionScore ──────────────────────────────────────────────

    [Test]
    public void CalculateEvolutionScore_OnlyCountsStatsWherecriteriaIsGreaterThanZero()
    {
        // criteria only has HP and Off set
        MainCriteriaStats criteria = new(hp: 1000, off: 100);

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 1000, userMp: 2000, userOff: 150, userDef: 200, userSpeed: 300, userBrains: 400,
            criteria, carriedOverStatTotal: 0, carriedOverStatCount: 0, useCarriedOverStats: false);

        // HP/10 = 100, Off = 150 → total 250, count 2 → score 125
        result.EvolutionScore.ShouldBe(125);
        result.StatTotal.ShouldBe(250);
        result.StatCount.ShouldBe(2);
    }

    [Test]
    public void CalculateEvolutionScore_DividesHpAndMpByTen()
    {
        MainCriteriaStats criteria = new(hp: 1, mp: 1);

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 1000, userMp: 2000, userOff: 0, userDef: 0, userSpeed: 0, userBrains: 0,
            criteria, 0, 0, false);

        // HP/10=100, MP/10=200 → total 300, count 2 → score 150
        result.EvolutionScore.ShouldBe(150);
        result.StatTotal.ShouldBe(300);
        result.StatCount.ShouldBe(2);
    }

    [Test]
    public void CalculateEvolutionScore_AllSixStatsCounted_WhenAllCriteriaAreSet()
    {
        MainCriteriaStats criteria = new(hp: 1, mp: 1, off: 1, def: 1, speed: 1, brains: 1);

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 1000, userMp: 1000, userOff: 100, userDef: 100, userSpeed: 100, userBrains: 100,
            criteria, 0, 0, false);

        // HP/10=100, MP/10=100, Off=100, Def=100, Speed=100, Brains=100 → total 600, count 6 → score 100
        result.EvolutionScore.ShouldBe(100);
        result.StatTotal.ShouldBe(600);
        result.StatCount.ShouldBe(6);
    }

    [Test]
    public void CalculateEvolutionScore_WithCarryOver_IncludesPreviousTotal()
    {
        MainCriteriaStats criteria = new(off: 1);

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 0, userMp: 0, userOff: 200, userDef: 0, userSpeed: 0, userBrains: 0,
            criteria, carriedOverStatTotal: 100, carriedOverStatCount: 1, useCarriedOverStats: true);

        // Off=200, carried total=100, carried count=1 → (200+100)/(1+1) = 150
        result.EvolutionScore.ShouldBe(150);
        result.StatTotal.ShouldBe(300);
        result.StatCount.ShouldBe(2);
    }

    [Test]
    public void CalculateEvolutionScore_WithoutCarryOver_IgnoresPreviousTotal()
    {
        MainCriteriaStats criteria = new(off: 1);

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 0, userMp: 0, userOff: 200, userDef: 0, userSpeed: 0, userBrains: 0,
            criteria, carriedOverStatTotal: 999, carriedOverStatCount: 10, useCarriedOverStats: false);

        // carriedOver ignored → Off=200/1 = 200
        result.EvolutionScore.ShouldBe(200);
        result.StatTotal.ShouldBe(200);
        result.StatCount.ShouldBe(1);
    }

    [Test]
    public void CalculateEvolutionScore_NoCriteriaSet_ReturnsZeroScore()
    {
        MainCriteriaStats criteria = new();

        EvolutionScoreCalculationResult result = FromRookieOrChampionEvolutionScoreCalculator.CalculateEvolutionScore(
            userHp: 1000, userMp: 1000, userOff: 100, userDef: 100, userSpeed: 100, userBrains: 100,
            criteria, 0, 0, false);

        result.EvolutionScore.ShouldBe(0);
        result.StatTotal.ShouldBe(0);
        result.StatCount.ShouldBe(0);
    }
}