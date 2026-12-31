using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromInTraining;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using NUnit.Framework;
using Shared;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionCriteria;

/// <summary>
/// The evolutions as they are in the tables of the US game, Vice and its patches. The expected values are read from the games, not from this project.
/// </summary>
[TestFixture]
public sealed class GameEvolutionTablesTests
{
    private const GameVariant MYOTISMON = GameVariant.Vice | GameVariant.MyotismonPatch;
    private const GameVariant PANJYAMON = GameVariant.Vice | GameVariant.PanjyamonPatch;
    private const GameVariant BOTH_PATCHES = GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch;

    private static GameVariant[] AllVariants => [GameVariant.Original, GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES];

    [TearDown]
    public void TearDown() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

    // The stats are HP, MP, offense, defense, speed and brains.
    [TestCase(EvolutionResult.Agumon, "stats 10 10 1 0 0 0, care mistakes >=0, weight 15, techniques 0, from Koromon")]
    [TestCase(EvolutionResult.Airdramon, "stats 0 1000 0 0 100 100, care mistakes <=1, weight 30, discipline 90, techniques 35")]
    [TestCase(EvolutionResult.Andromon, "stats 2000 4000 200 400 200 400, care mistakes <=5, weight 40, discipline 95, battles >=30, techniques 30")]
    [TestCase(EvolutionResult.Angemon, "stats 0 1000 0 0 0 100, care mistakes <=0, weight 20, techniques 35, from Patamon")]
    [TestCase(EvolutionResult.Bakemon, "stats 0 1000 0 0 0 0, care mistakes >=3, weight 20, happiness 50, techniques 28")]
    [TestCase(EvolutionResult.Betamon, "stats 10 10 0 1 0 0, care mistakes >=0, weight 15, techniques 0, from Tanemon")]
    [TestCase(EvolutionResult.Birdramon, "stats 0 0 0 0 100 0, care mistakes >=3, weight 20, techniques 35, from Biyomon")]
    [TestCase(EvolutionResult.Biyomon, "stats 0 10 0 1 1 0, care mistakes >=0, weight 15, techniques 0, from Tokomon")]
    [TestCase(EvolutionResult.Centarumon, "stats 0 0 0 0 0 100, care mistakes <=3, weight 30, discipline 60, techniques 28")]
    [TestCase(EvolutionResult.Coelamon, "stats 0 0 0 100 0 0, care mistakes >=3, weight 30, battles <=5, techniques 35")]
    [TestCase(EvolutionResult.Digitamamon, "stats 3000 3000 400 400 400 300, care mistakes <=0, weight 10, battles >=100, techniques 49")]
    [TestCase(EvolutionResult.Drimogemon, "stats 0 0 100 0 0 0, care mistakes >=3, weight 40, happiness 50, techniques 28")]
    [TestCase(EvolutionResult.Elecmon, "stats 10 0 1 0 1 0, care mistakes >=0, weight 15, techniques 0, from Tsunomon")]
    [TestCase(EvolutionResult.Etemon, "stats 2000 3000 400 200 400 300, care mistakes <=0, weight 15, battles >=50, techniques 49")]
    [TestCase(EvolutionResult.Frigimon, "stats 0 1000 0 0 0 100, care mistakes <=5, weight 30, happiness 50, techniques 28")]
    [TestCase(EvolutionResult.Gabumon, "stats 0 0 0 1 1 1, care mistakes >=0, weight 15, techniques 0, from Koromon")]
    [TestCase(EvolutionResult.Garurumon, "stats 0 1000 0 0 100 0, care mistakes <=1, weight 30, discipline 90, techniques 28")]
    [TestCase(EvolutionResult.Gigadramon, "stats 4000 5000 600 0 400 0, care mistakes <=10, weight 45, battles >=30, techniques 30")]
    [TestCase(EvolutionResult.Giromon, "stats 0 0 400 0 300 400, care mistakes >=15, weight 5, happiness 95, battles >=100, techniques 35")]
    [TestCase(EvolutionResult.Greymon, "stats 0 0 100 100 100 100, care mistakes <=1, weight 30, discipline 90, techniques 35")]
    [TestCase(EvolutionResult.HerculesKabuterimon, "stats 7000 0 400 600 400 0, care mistakes <=5, weight 55, battles <=0, techniques 40")]
    [TestCase(EvolutionResult.Kabuterimon, "stats 1000 1000 100 0 100 0, care mistakes <=1, weight 30, techniques 35, from Kunemon")]
    [TestCase(EvolutionResult.Kokatorimon, "stats 1000 0 0 0 0 0, care mistakes >=3, weight 30, techniques 28, from Biyomon")]
    [TestCase(EvolutionResult.Kuwagamon, "stats 1000 1000 100 0 100 0, care mistakes >=5, weight 30, techniques 28, from Kunemon")]
    [TestCase(EvolutionResult.Leomon, "stats 0 0 100 0 100 100, care mistakes <=1, weight 20, battles >=10, techniques 35")]
    [TestCase(EvolutionResult.Machinedramon, "stats 5000 5000 500 500 500 500, care mistakes >=10, weight 55, battles >=100, techniques 49")]
    [TestCase(EvolutionResult.Mamemon, "stats 0 0 400 300 300 400, care mistakes >=15, weight 5, happiness 90, techniques 25")]
    [TestCase(EvolutionResult.Megadramon, "stats 3000 5000 500 300 400 400, care mistakes <=10, weight 55, battles >=30, techniques 30")]
    [TestCase(EvolutionResult.MegaSeadramon, "stats 0 4000 500 400 0 400, care mistakes <=5, weight 30, battles <=0, techniques 40")]
    [TestCase(EvolutionResult.Meramon, "stats 0 0 100 0 0 0, care mistakes >=5, weight 20, battles >=10, techniques 28")]
    [TestCase(EvolutionResult.MetalEtemon, "stats 0 4000 600 0 500 300, care mistakes <=0, weight 35, battles >=50, techniques 49")]
    [TestCase(EvolutionResult.MetalGreymon, "stats 4000 3000 500 500 300 300, care mistakes <=10, weight 65, discipline 95, battles >=30, techniques 30")]
    [TestCase(EvolutionResult.MetalMamemon, "stats 0 0 500 400 400 400, care mistakes <=15, weight 10, happiness 95, techniques 30")]
    [TestCase(EvolutionResult.Mojyamon, "stats 1000 0 0 0 0 0, care mistakes >=5, weight 20, battles <=5, techniques 28")]
    [TestCase(EvolutionResult.Monochromon, "stats 1000 0 0 100 0 100, care mistakes <=3, weight 40, battles <=5, techniques 35")]
    [TestCase(EvolutionResult.Monzaemon, "stats 3000 3000 300 300 300 300, care mistakes <=0, weight 40, battles >=50, techniques 49")]
    [TestCase(EvolutionResult.Myotismon, "stats 0 5000 400 0 400 600, care mistakes <=3, weight 30, discipline 100, techniques 49, from Devimon")]
    [TestCase(EvolutionResult.Ninjamon, "stats 0 1000 100 0 100 0, care mistakes <=1, weight 10, battles >=15, techniques 35")]
    [TestCase(EvolutionResult.Ogremon, "stats 1000 0 100 0 0 0, care mistakes >=5, weight 30, battles >=15, techniques 35")]
    [TestCase(EvolutionResult.Palmon, "stats 0 10 0 0 1 1, care mistakes >=0, weight 15, techniques 0, from Tanemon")]
    [TestCase(EvolutionResult.Panjyamon, "stats 0 0 100 0 100 100, care mistakes <=1, weight 20, battles >=10, techniques 35")]
    [TestCase(EvolutionResult.Patamon, "stats 10 0 1 0 0 1, care mistakes >=0, weight 15, techniques 0, from Tokomon")]
    [TestCase(EvolutionResult.Penguinmon, "stats 0 10 0 1 0 1, care mistakes >=0, weight 15, techniques 0, from Tsunomon")]
    [TestCase(EvolutionResult.Phoenixmon, "stats 4000 4000 0 0 400 600, care mistakes <=3, weight 30, discipline 100, battles <=0, techniques 40")]
    [TestCase(EvolutionResult.Piximon, "stats 0 0 300 300 400 400, care mistakes >=15, weight 5, happiness 95, techniques 25")]
    [TestCase(EvolutionResult.Seadramon, "stats 1000 1000 0 0 0 0, care mistakes >=3, weight 30, battles <=5, techniques 28")]
    [TestCase(EvolutionResult.Shellmon, "stats 1000 0 0 100 0 0, care mistakes >=5, weight 40, techniques 35, from Betamon")]
    [TestCase(EvolutionResult.SkullGreymon, "stats 4000 6000 400 400 200 500, care mistakes >=10, weight 30, battles >=40, techniques 45")]
    [TestCase(EvolutionResult.Tyrannomon, "stats 1000 0 0 100 0 0, care mistakes <=5, weight 30, battles <=5, techniques 28")]
    [TestCase(EvolutionResult.Unimon, "stats 1000 0 0 0 100 0, care mistakes <=3, weight 30, battles >=10, techniques 35")]
    [TestCase(EvolutionResult.Vegiemon, "stats 0 1000 0 0 0 0, care mistakes >=5, weight 10, happiness 50, techniques 21")]
    [TestCase(EvolutionResult.Weregarurumon, "stats 4000 0 0 400 400 400, care mistakes <=3, weight 30, battles >=10, techniques 30, from Garurumon")]
    [TestCase(EvolutionResult.Whamon, "stats 1000 0 0 0 0 100, care mistakes <=5, weight 40, discipline 60, techniques 28")]
    public void Requirements_ShouldBeThoseOfTheGame(EvolutionResult evolution, string expected)
    {
        // Arrange
        IEvolutionCriteria criteria = typeof(IEvolutionCriteria).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type != typeof(LiveEvolutionCriteria) && type.IsAssignableTo(typeof(IEvolutionCriteria)))
            .Select(type => (IEvolutionCriteria)Activator.CreateInstance(type)!)
            .Single(candidate => candidate.EvolutionResult == evolution);

        // Act & Assert
        Describe(criteria).ShouldBe(expected);
        criteria.EvolutionStage.ShouldBe(EvolutionStageMapper.Get(Enum.Parse<DigimonName>(evolution.ToString())));
    }

    [TestCaseSource(nameof(Paths))]
    public void Evolutions_ShouldBeThoseOfTheGameInTheSameOrder(DigimonName digimon, string expected, GameVariant[] variants)
    {
        foreach (GameVariant variant in variants)
        {
            // Arrange
            UserConfigurationManager.SetEvolutionCalculatorMode(variant);

            // Act
            IEnumerable<IEvolutionCriteria> evolutions = EvolutionStageMapper.Get(digimon) == EvolutionStage.InTraining
                ? new FromInTrainingEvolutionMapper()[digimon]
                : new FromRookieOrChampionEvolutionMapper().GetEvolutionCriteria(digimon);

            // Assert
            string.Join(", ", evolutions.Select(evolution => evolution.EvolutionResult)).ShouldBe(expected, variant.ToString());
        }
    }

    private static IEnumerable<TestCaseData> Paths()
    {
        yield return new TestCaseData(DigimonName.Agumon, "Greymon, Meramon, Birdramon, Centarumon, Monochromon, Tyrannomon", AllVariants);
        yield return new TestCaseData(DigimonName.Airdramon, "Megadramon, Phoenixmon", AllVariants);
        yield return new TestCaseData(DigimonName.Angemon, "Andromon, Phoenixmon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Angemon, "MetalEtemon, Andromon, Phoenixmon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Bakemon, "SkullGreymon, Giromon", AllVariants);
        yield return new TestCaseData(DigimonName.Betamon, "Seadramon, Whamon, Shellmon, Coelamon", AllVariants);
        yield return new TestCaseData(DigimonName.Birdramon, "Phoenixmon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Birdramon, "Phoenixmon, Gigadramon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Biyomon, "Birdramon, Airdramon, Kokatorimon, Unimon, Kabuterimon", AllVariants);
        yield return new TestCaseData(DigimonName.Centarumon, "Andromon, Giromon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Centarumon, "Gigadramon, Andromon, Giromon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Coelamon, "MegaSeadramon", new[] { GameVariant.Original, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Coelamon, "MegaSeadramon, Weregarurumon", new[] { GameVariant.Vice, MYOTISMON });
        yield return new TestCaseData(DigimonName.Devimon, "Myotismon, SkullGreymon, Megadramon", new[] { MYOTISMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Devimon, "SkullGreymon, Megadramon", new[] { GameVariant.Original, GameVariant.Vice, PANJYAMON });
        yield return new TestCaseData(DigimonName.Drimogemon, "MetalGreymon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Drimogemon, "MetalGreymon, MetalEtemon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Elecmon, "Leomon, Angemon, Bakemon, Kokatorimon", AllVariants);
        yield return new TestCaseData(DigimonName.Frigimon, "MetalMamemon, Mamemon", new[] { GameVariant.Original, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Frigimon, "Weregarurumon, MetalMamemon, Mamemon", new[] { GameVariant.Vice, MYOTISMON });
        yield return new TestCaseData(DigimonName.Gabumon, "Centarumon, Monochromon, Drimogemon, Tyrannomon, Ogremon, Garurumon", new[] { GameVariant.Original, GameVariant.Vice, MYOTISMON });
        yield return new TestCaseData(DigimonName.Gabumon, "Centarumon, Monochromon, Drimogemon, Tyrannomon, Panjyamon, Garurumon", new[] { PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Garurumon, "SkullGreymon, MegaSeadramon", new[] { GameVariant.Original, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Garurumon, "Weregarurumon, SkullGreymon, MegaSeadramon", new[] { GameVariant.Vice, MYOTISMON });
        yield return new TestCaseData(DigimonName.Greymon, "Gigadramon, MetalGreymon, SkullGreymon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Greymon, "MetalGreymon, SkullGreymon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Kabuterimon, "HerculesKabuterimon, MetalMamemon", AllVariants);
        yield return new TestCaseData(DigimonName.Kokatorimon, "Phoenixmon, Piximon", AllVariants);
        yield return new TestCaseData(DigimonName.Koromon, "Agumon, Gabumon", AllVariants);
        yield return new TestCaseData(DigimonName.Kunemon, "Bakemon, Kabuterimon, Kuwagamon, Vegiemon", AllVariants);
        yield return new TestCaseData(DigimonName.Kuwagamon, "HerculesKabuterimon, Piximon", AllVariants);
        yield return new TestCaseData(DigimonName.Leomon, "Andromon, Mamemon", AllVariants);
        yield return new TestCaseData(DigimonName.Meramon, "Gigadramon, MetalGreymon, Andromon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Meramon, "MetalGreymon, Andromon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Mojyamon, "SkullGreymon, Mamemon", AllVariants);
        yield return new TestCaseData(DigimonName.Monochromon, "MetalGreymon, MetalMamemon", AllVariants);
        yield return new TestCaseData(DigimonName.Nanimon, "Digitamamon", new[] { GameVariant.Original, GameVariant.Vice, PANJYAMON });
        yield return new TestCaseData(DigimonName.Nanimon, "Digitamamon, Myotismon", new[] { MYOTISMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Ninjamon, "Piximon, MetalMamemon, Mamemon", AllVariants);
        yield return new TestCaseData(DigimonName.Numemon, "Monzaemon", new[] { GameVariant.Original, MYOTISMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Numemon, "Monzaemon, Machinedramon", new[] { GameVariant.Vice, PANJYAMON });
        yield return new TestCaseData(DigimonName.Ogremon, "Andromon, Giromon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Ogremon, "MetalEtemon, Andromon, Giromon", new[] { GameVariant.Vice, MYOTISMON, PANJYAMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Palmon, "Kuwagamon, Vegiemon, Ninjamon, Whamon, Coelamon", AllVariants);
        yield return new TestCaseData(DigimonName.Panjyamon, "Gigadramon, MetalEtemon, Machinedramon", new[] { PANJYAMON });
        yield return new TestCaseData(DigimonName.Panjyamon, "Gigadramon, MetalEtemon, Myotismon", new[] { BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Patamon, "Drimogemon, Tyrannomon, Ogremon, Leomon, Angemon, Unimon", AllVariants);
        yield return new TestCaseData(DigimonName.Penguinmon, "Whamon, Shellmon, Garurumon, Frigimon, Mojyamon", AllVariants);
        yield return new TestCaseData(DigimonName.Seadramon, "Megadramon, MegaSeadramon", AllVariants);
        yield return new TestCaseData(DigimonName.Shellmon, "HerculesKabuterimon, MegaSeadramon", AllVariants);
        yield return new TestCaseData(DigimonName.Sukamon, "Etemon", new[] { GameVariant.Original, MYOTISMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Sukamon, "Etemon, Machinedramon", new[] { GameVariant.Vice, PANJYAMON });
        yield return new TestCaseData(DigimonName.Tanemon, "Palmon, Betamon", AllVariants);
        yield return new TestCaseData(DigimonName.Tokomon, "Patamon, Biyomon", AllVariants);
        yield return new TestCaseData(DigimonName.Tsunomon, "Elecmon, Penguinmon", AllVariants);
        yield return new TestCaseData(DigimonName.Tyrannomon, "MetalGreymon, Megadramon", AllVariants);
        yield return new TestCaseData(DigimonName.Unimon, "Giromon, Phoenixmon", AllVariants);
        yield return new TestCaseData(DigimonName.Vegiemon, "Piximon", new[] { GameVariant.Original });
        yield return new TestCaseData(DigimonName.Vegiemon, "Piximon, Machinedramon", new[] { GameVariant.Vice, PANJYAMON });
        yield return new TestCaseData(DigimonName.Vegiemon, "Piximon, Myotismon", new[] { MYOTISMON, BOTH_PATCHES });
        yield return new TestCaseData(DigimonName.Whamon, "MegaSeadramon, Mamemon", AllVariants);
    }

    private static string Describe(IEvolutionCriteria criteria)
    {
        MainCriteriaStats stats = criteria.Stats;
        BonusCriteria bonus = criteria.BonusCriteria;
        List<string> parts =
        [
            $"stats {stats.Hp} {stats.Mp} {stats.Off} {stats.Def} {stats.Speed} {stats.Brains}",
            $"care mistakes {GetLimit(criteria.CareMistakes.IsCareMistakesCriteriaAMaximum)}{criteria.CareMistakes.CareMistakes}",
            $"weight {criteria.Weight.WeightTarget}"
        ];

        if (bonus.Happiness >= 0)
        {
            parts.Add($"happiness {bonus.Happiness}");
        }

        if (bonus.Discipline >= 0)
        {
            parts.Add($"discipline {bonus.Discipline}");
        }

        if (bonus.Battles >= 0)
        {
            parts.Add($"battles {GetLimit(bonus.IsBattlesCriteriaAMaximum)}{bonus.Battles}");
        }

        parts.Add($"techniques {bonus.TechniqueCount}");

        if (bonus.PrecursorDigimon is not null)
        {
            parts.Add($"from {bonus.PrecursorDigimon}");
        }

        return string.Join(", ", parts);
    }

    private static string GetLimit(bool isMaximum) => isMaximum ? "<=" : ">=";
}