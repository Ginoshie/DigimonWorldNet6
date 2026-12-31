using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteriaCalculation.FromRookieOrChampion;
using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.DataObjects.EvolutionCriteria;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using DigimonWorld.Frontend.Common.EvolutionTree;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Common.Tests.EvolutionTree;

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

    [TestCase(DigimonName.Agumon)]
    [TestCase(DigimonName.Kunemon)]
    [TestCase(DigimonName.Greymon)]
    [TestCase(DigimonName.Seadramon)]
    [TestCase(DigimonName.Garurumon)]
    public void IsEnabled_ShouldAgreeWithCalculator_ForRookiesAndChampions(DigimonName digimon)
    {
        // Arrange
        Random random = new(1);
        FromRookieOrChampionEvolutionCalculator calculator = new();

        foreach (IEvolutionCriteria criteria in EvolutionPathProvider.GetEvolutionCriteria(digimon))
        {
            for (int i = 0; i < 1000; i++)
            {
                // Around what is needed, so every category is met about half of the time.
                int Near(int needed, int margin) => Math.Max(0, needed + random.Next(-margin, 2 * margin));
                int weight = random.Next(criteria.Weight.LowerWeightLimit - 3, criteria.Weight.UpperWeightLimit + 4);
                int[] stats = [Near(criteria.Stats.Hp, 20), Near(criteria.Stats.Mp, 20), Near(criteria.Stats.Off, 2), Near(criteria.Stats.Def, 2), Near(criteria.Stats.Speed, 2), Near(criteria.Stats.Brains, 2)];
                int careMistakes = Near(criteria.CareMistakes.CareMistakes, 2), battles = Near(criteria.BonusCriteria.Battles, 2), techniques = Near(criteria.BonusCriteria.TechniqueCount, 2);
                int happiness = random.Next(-100, 101), discipline = random.Next(0, 101);

                // Act
                CriteriaColumnViewModel column = new(digimon, "", "", criteria, stats[0], stats[1], stats[2], stats[3], stats[4], stats[5], weight, careMistakes, happiness, discipline, battles, techniques);

                // Assert
                EvolutionResult result = calculator.DetermineEvolutionResult(new EvolutionCalculationInput(digimon, stats[0], stats[1], stats[2], stats[3], stats[4], stats[5], careMistakes, weight, happiness, discipline, battles, techniques), [criteria]);
                column.IsEnabled.ShouldBe(result == criteria.EvolutionResult, $"{criteria.EvolutionResult}: {string.Join(' ', stats)}, weight {weight}, care {careMistakes}, happiness {happiness}, discipline {discipline}, battles {battles}, techniques {techniques}");
            }
        }
    }

    [TestCase(0, true)]
    [TestCase(-1, false)]
    public void Marks_ShouldTellWhatIsMet_WhenTheDigimonJustHasEnoughOrNot(int difference, bool isMet)
    {
        // Arrange
        LiveEvolutionCriteria criteria = Create(new MainCriteriaStats(100, 200, 30, 40, 50, 60), new MainCriteriaCareMistakes(3), new BonusCriteria(70, 80, 9, false, 10, DigimonName.Agumon));

        // Act
        CriteriaColumnViewModel sut = new(isMet ? DigimonName.Agumon : DigimonName.Gabumon, "", "", criteria,
            100 + difference, 200 + difference, 30 + difference, 40 + difference, 50 + difference, 60 + difference, 15 + difference, 3 + difference, 70 + difference, 80 + difference, 9 + difference, 10 + difference);

        // Assert
        new[] { sut.IsHpMet, sut.IsMpMet, sut.IsOffMet, sut.IsDefMet, sut.IsSpeedMet, sut.IsBrainsMet, sut.IsWeightMet, sut.IsCareMistakesMet, sut.IsHappinessMet, sut.IsDisciplineMet, sut.IsBattlesMet, sut.IsTechniqueCountMet, sut.IsPrecursorMet }
            .ShouldAllBe(mark => mark == isMet);
        sut.IsEnabled.ShouldBe(isMet);
        new[] { sut.Hp, sut.Mp, sut.Off, sut.Def, sut.Speed, sut.Brains, sut.Weight, sut.CareMistakes, sut.Happiness, sut.Discipline, sut.Battles, sut.TechniqueCount, sut.Precursor }
            .ShouldBe(["100", "200", "30", "40", "50", "60", "15 - 25", "≥ 3", "70", "80", "≥ 9", "10", "Agumon"]);
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    public void Marks_ShouldTellWhatIsMet_WhenThereIsAMaximum(int difference, bool isMet)
    {
        // Arrange
        LiveEvolutionCriteria criteria = Create(new MainCriteriaStats(100), new MainCriteriaCareMistakes(3, true), new BonusCriteria(battles: 9, techniqueCount: -1));

        // Act
        CriteriaColumnViewModel sut = new(DigimonName.Agumon, "", "", criteria, 100, 0, 0, 0, 0, 0, 25 + difference, 3 + difference, 0, 0, 9 + difference, 0);

        // Assert
        (sut.IsWeightMet, sut.IsCareMistakesMet, sut.IsBattlesMet, sut.IsEnabled).ShouldBe((isMet, isMet, isMet, isMet));
        (sut.CareMistakes, sut.Battles).ShouldBe(("≤ 3", "≤ 9"));
    }

    [Test]
    public void Marks_ShouldBeEmpty_WhenNothingIsNeeded()
    {
        // Arrange
        LiveEvolutionCriteria criteria = Create(new MainCriteriaStats(), new MainCriteriaCareMistakes(), new BonusCriteria(techniqueCount: -1), 0);

        // Act
        CriteriaColumnViewModel sut = new(DigimonName.Agumon, "", "", criteria, 100, 100, 100, 100, 100, 100, 50, 5, 100, 100, 5, 5);

        // Assert
        new[] { sut.IsHpMet, sut.IsMpMet, sut.IsOffMet, sut.IsDefMet, sut.IsSpeedMet, sut.IsBrainsMet, sut.IsCareMistakesMet, sut.IsHappinessMet, sut.IsDisciplineMet, sut.IsBattlesMet, sut.IsTechniqueCountMet }.ShouldAllBe(mark => mark == null);
        new[] { sut.Hp, sut.Mp, sut.Off, sut.Def, sut.Speed, sut.Brains, sut.Weight, sut.CareMistakes, sut.Happiness, sut.Discipline, sut.Battles, sut.TechniqueCount, sut.Precursor }.ShouldAllBe(text => text == "");
        sut.IsPrecursorMet.ShouldBe(false);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    public void Marks_ShouldOnlyBeOnTheHighestStat_WhenItIsForARookie(int highest)
    {
        // Arrange: HP and MP count for a tenth.
        int[] stats = [10, 10, 1, 1, 1, 1];
        stats[highest] *= 5;

        // Act
        CriteriaColumnViewModel sut = new(DigimonName.Koromon, "", "", Create(new MainCriteriaStats(1, 1, 1, 1, 1, 1), new MainCriteriaCareMistakes(0), new BonusCriteria(techniqueCount: -1), stage: EvolutionStage.Rookie),
            stats[0], stats[1], stats[2], stats[3], stats[4], stats[5], 20, 0, 0, 0, 0, 0);

        // Assert
        new[] { sut.IsHpMet, sut.IsMpMet, sut.IsOffMet, sut.IsDefMet, sut.IsSpeedMet, sut.IsBrainsMet }.ShouldBe(Enumerable.Range(0, 6).Select(stat => (bool?)(stat == highest)));
        (sut.EvolutionScore, sut.IsEnabled).ShouldBe((3, true));
    }

    [Test]
    public void UpdateUserStats_ShouldThrow_WhenTheEvolutionIsNoStageThatCanBeReached()
    {
        // Act
        Action act = () => new CriteriaColumnViewModel(DigimonName.Agumon, "", "", Create(new MainCriteriaStats(), new MainCriteriaCareMistakes(), new BonusCriteria(), stage: EvolutionStage.Fresh), 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        // Assert
        act.ShouldThrow<ArgumentOutOfRangeException>();
    }

    private static LiveEvolutionCriteria Create(MainCriteriaStats stats, MainCriteriaCareMistakes careMistakes, BonusCriteria bonus, int weight = 20, EvolutionStage stage = EvolutionStage.Champion) => new()
    {
        EvolutionStage = stage,
        EvolutionResult = EvolutionResult.Greymon,
        Stats = stats,
        CareMistakes = careMistakes,
        Weight = new MainCriteriaWeight(weight),
        BonusCriteria = bonus
    };

    [Test]
    public void Marks_ShouldBeThere_WhenZeroIsNeeded()
    {
        // Arrange
        LiveEvolutionCriteria criteria = Create(new MainCriteriaStats(), new MainCriteriaCareMistakes(0), new BonusCriteria(0, 0, 0, techniqueCount: 0));

        // Act
        CriteriaColumnViewModel met = new(DigimonName.Agumon, "", "", criteria, 0, 0, 0, 0, 0, 0, 20, 0, 0, 0, 0, 0);
        CriteriaColumnViewModel notMet = new(DigimonName.Agumon, "", "", criteria, 0, 0, 0, 0, 0, 0, 20, 0, -1, -1, 1, 0);

        // Assert: a technique count of zero is always met, so there is nothing to show.
        (met.IsCareMistakesMet, met.IsHappinessMet, met.IsDisciplineMet, met.IsBattlesMet, met.IsTechniqueCountMet).ShouldBe((true, true, true, true, null));
        (notMet.IsHappinessMet, notMet.IsDisciplineMet, notMet.IsBattlesMet).ShouldBe((false, false, false));
        (met.CareMistakes, met.Happiness, met.Discipline, met.Battles, met.TechniqueCount).ShouldBe(("≥ 0", "0", "0", "≤ 0", ""));
    }

    [TestCase(0, -1, -1)]
    [TestCase(-1, 0, -1)]
    [TestCase(-1, -1, 0)]
    public void IsEnabled_ShouldCountABonusOfZero_WhenOnlyThatOneIsMet(int happiness, int discipline, int techniqueCount)
    {
        // Arrange: the weight is wrong, so the bonus decides.
        LiveEvolutionCriteria criteria = Create(new MainCriteriaStats(), new MainCriteriaCareMistakes(0), new BonusCriteria(happiness, discipline, -1, techniqueCount: techniqueCount));

        // Act & Assert
        new CriteriaColumnViewModel(DigimonName.Agumon, "", "", criteria, 0, 0, 0, 0, 0, 0, 50, 0, 0, 0, 0, 0).IsEnabled.ShouldBeTrue();
    }

    [Test]
    public void Marks_ShouldBeEmpty_WhenARookieNeedsNoStats()
    {
        // Act
        CriteriaColumnViewModel sut = new(DigimonName.Koromon, "", "", Create(new MainCriteriaStats(), new MainCriteriaCareMistakes(0), new BonusCriteria(), stage: EvolutionStage.Rookie), 10, 1, 1, 1, 1, 1, 20, 0, 0, 0, 0, 0);

        // Assert
        new[] { sut.IsHpMet, sut.IsMpMet, sut.IsOffMet, sut.IsDefMet, sut.IsSpeedMet, sut.IsBrainsMet }.ShouldAllBe(mark => mark == null);
    }
}