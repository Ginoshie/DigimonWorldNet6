using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using NUnit.Framework;
using Shared;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shared.Services;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCriteria;

/// <summary>
/// Sanity checks on the hand-entered game data, to catch typos such as an extra digit.
/// </summary>
[TestFixture]
public sealed class EvolutionCriteriaDataTests
{
    [TearDown]
    public void TearDown() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

    private static IEnumerable<TestCaseData> AllCriteria() =>
        typeof(IEvolutionCriteria).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type != typeof(LiveEvolutionCriteria) && type.IsAssignableTo(typeof(IEvolutionCriteria)))
            .Select(type => new TestCaseData((IEvolutionCriteria)Activator.CreateInstance(type)!).SetArgDisplayNames(type.FullName!.Split("EvolutionCriteria.").Last()));

    [TestCaseSource(nameof(AllCriteria))]
    public void Stats_ShouldBeReachableInGame_ForEveryEvolution(IEvolutionCriteria criteria)
    {
        // Act
        MainCriteriaStats stats = criteria.Stats;

        // Assert
        stats.Hp.ShouldBeInRange(0, 9999);
        stats.Mp.ShouldBeInRange(0, 9999);
        stats.Off.ShouldBeInRange(0, 999);
        stats.Def.ShouldBeInRange(0, 999);
        stats.Speed.ShouldBeInRange(0, 999);
        stats.Brains.ShouldBeInRange(0, 999);
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void Evolutions_ShouldOnlyLeadToDigimonInTheGame_ForEveryRookieAndChampion(GameVariant variant)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);
        FromRookieOrChampionEvolutionMapper mapper = new();
        DigimonName[] available = DigimonTypes.Get(variant).ToArray();

        // Act
        string[] invalidPaths = available
            .Where(digimon => EvolutionStageMapper.Get(digimon) is EvolutionStage.Rookie or EvolutionStage.Champion)
            .SelectMany(digimon => mapper.GetEvolutionCriteria(digimon).Select(criteria => (From: digimon, To: criteria.EvolutionResult.ToDigimonType())))
            .Where(path => !available.Contains(path.To))
            .Select(path => $"{path.From} -> {path.To}")
            .ToArray();

        // Assert
        invalidPaths.ShouldBeEmpty();
    }
}