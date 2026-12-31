using DigimonWorld.Evolution.Calculator.Core.EvolutionCriteria.Live;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using MemoryAccess.MemoryValues.Evolution;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class LiveEvolutionCriteriaProviderTests
{
    private const int AGUMON_ID = 3;
    private const byte GREYMON_ID = 5;
    private const byte HERCULES_KABUTERIMON_ID = 60;

    private static readonly short[] _greymonRequirement = [-1, -1, 120, 100, -1, 100, 100, 1, 30, 90, -1, 5, 35, 1 | 16];

    [Test]
    public void Create_ShouldReadEveryRequirement_WhenGameHasEvolutions()
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteEvolutions(AGUMON_ID, GREYMON_ID, HERCULES_KABUTERIMON_ID);
        setup.Tables.WriteRequirement(HERCULES_KABUTERIMON_ID, AGUMON_ID, 700, -1, -1, -1, -1, -1, 5, 55, -1, 50, -1, -1, 0);

        // Act
        List<IEvolutionCriteria> result = LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon)!;

        // Assert
        result.Select(criteria => criteria.EvolutionResult).ShouldBe([EvolutionResult.Greymon, EvolutionResult.HerculesKabuterimon]);

        IEvolutionCriteria greymon = result[0];
        greymon.EvolutionStage.ShouldBe(EvolutionStage.Champion);
        new[] { greymon.Stats.Hp, greymon.Stats.Mp, greymon.Stats.Off, greymon.Stats.Def, greymon.Stats.Speed, greymon.Stats.Brains }.ShouldBe([0, 1200, 100, 0, 100, 100]);
        greymon.CareMistakes.CareMistakes.ShouldBe(1);
        greymon.CareMistakes.IsCareMistakesCriteriaAMaximum.ShouldBeTrue();
        greymon.Weight.WeightTarget.ShouldBe(30);
        greymon.BonusCriteria.Discipline.ShouldBe(90);
        greymon.BonusCriteria.Happiness.ShouldBe(-1);
        greymon.BonusCriteria.Battles.ShouldBe(5);
        greymon.BonusCriteria.IsBattlesCriteriaAMaximum.ShouldBeTrue();
        greymon.BonusCriteria.TechniqueCount.ShouldBe(35);
        greymon.BonusCriteria.PrecursorDigimon.ShouldBeNull();

        IEvolutionCriteria herculesKabuterimon = result[1];
        herculesKabuterimon.Stats.Hp.ShouldBe(7000);
        herculesKabuterimon.CareMistakes.IsCareMistakesCriteriaAMaximum.ShouldBeFalse();
        herculesKabuterimon.BonusCriteria.IsBattlesCriteriaAMaximum.ShouldBeFalse();
        herculesKabuterimon.BonusCriteria.Happiness.ShouldBe(50);
        herculesKabuterimon.BonusCriteria.PrecursorDigimon.ShouldBe(DigimonName.Agumon);
    }

    [Test]
    public void Create_ShouldReturnNull_WhenDigimonIsNotInTheGame()
    {
        // Act & Assert
        LiveEvolutionCriteriaProvider.Create(new SetupBuilder().Build(), DigimonName.Gabumon).ShouldBeNull();
    }

    [Test]
    public void Create_ShouldReturnNull_WhenDigimonHasNoEvolutions()
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteEvolutions(AGUMON_ID);

        // Act & Assert
        LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon).ShouldBeNull();
    }

    [TestCase((byte)7, TestName = "Create_ShouldReturnNull_WhenEvolutionHasNoKnownName")]
    [TestCase((byte)200, TestName = "Create_ShouldReturnNull_WhenEvolutionIdIsOutsideTheTable")]
    public void Create_ShouldReturnNull_WhenEvolutionIsUnknown(byte evolutionId)
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteEvolutions(AGUMON_ID, GREYMON_ID, evolutionId);

        // Act & Assert
        LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon).ShouldBeNull();
    }

    [Test]
    public void Create_ShouldReturnNull_WhenRequirementIsNotPlausible()
    {
        // Arrange
        SetupBuilder setup = new();
        short[] requirement = [.. _greymonRequirement];
        requirement[3] = 3200;
        setup.Tables.WriteRequirement(GREYMON_ID, requirement);

        // Act & Assert
        LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon).ShouldBeNull();
    }

    [TestCase(-1, true)]
    [TestCase(-2, false)]
    [TestCase(999, true)]
    [TestCase(1000, false)]
    public void Create_ShouldOnlyUseARequirement_WhenTheGameCanHaveIt(short value, bool isUsed)
    {
        // Arrange
        SetupBuilder setup = new();
        short[] requirement = [.. _greymonRequirement];
        requirement[3] = value;
        setup.Tables.WriteRequirement(GREYMON_ID, requirement);

        // Act & Assert
        (LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon) != null).ShouldBe(isUsed);
    }

    [Test]
    public void Create_ShouldNotUseTheEvolutionsOfAnother_WhenDigimonIsNotInTheGame()
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteEvolutions(1, GREYMON_ID);

        // Act & Assert
        LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Gabumon).ShouldBeNull();
    }

    [TestCase((byte)62, "Machinedramon", 62, EvolutionResult.Machinedramon)]
    [TestCase((byte)63, "WereGarurumon", 1, EvolutionResult.Weregarurumon)]
    [TestCase((byte)63, "Panjyamon", 48, EvolutionResult.Panjyamon)]
    [TestCase((byte)64, "Gigadramon", 15, EvolutionResult.Gigadramon)]
    [TestCase((byte)65, "MetalEtemon", 29, EvolutionResult.MetalEtemon)]
    public void Create_ShouldReadRequirementWhereViceKeepsIt_WhenEvolutionWasAddedByVice(byte evolutionId, string name, int requirementEntry, EvolutionResult expected)
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteName(evolutionId, name);
        setup.Tables.WriteEvolutions(AGUMON_ID, evolutionId);
        setup.Tables.WriteRequirement(requirementEntry, -1, 400, -1, -1, -1, -1, -1, 3, 45, -1, -1, 30, 30, 16);

        // Act
        IEvolutionCriteria result = LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Agumon)!.Single();

        // Assert
        result.EvolutionResult.ShouldBe(expected);
        result.Stats.Hp.ShouldBe(4000);
        result.Weight.WeightTarget.ShouldBe(45);
    }

    [Test]
    public void Create_ShouldReadEvolutionsFromEntryBeforeIt_ForPanjyamon()
    {
        // Arrange
        SetupBuilder setup = new();
        setup.Tables.WriteName(63, "Panjyamon");
        setup.Tables.WriteEvolutions(62, GREYMON_ID);

        // Act
        List<IEvolutionCriteria> result = LiveEvolutionCriteriaProvider.Create(setup.Build(), DigimonName.Panjyamon)!;

        // Assert
        result.Single().EvolutionResult.ShouldBe(EvolutionResult.Greymon);
    }

    private sealed class SetupBuilder
    {
        private readonly FakeRam _ram = new();

        public SetupBuilder()
        {
            Tables = new EvolutionTables((offset, value) => _ram.WriteByte(offset, value));
            Tables.WriteName(AGUMON_ID, "Agumon");
            Tables.WriteName(GREYMON_ID, "Greymon");
            Tables.WriteName(HERCULES_KABUTERIMON_ID, "H-Kabuterimon");
            Tables.WriteEvolutions(AGUMON_ID, GREYMON_ID);
            Tables.WriteRequirement(GREYMON_ID, _greymonRequirement);
        }

        public EvolutionTables Tables { get; }

        public EvolutionData Build()
        {
            EvolutionData data = new(_ram, FakeRam.Psx);
            data.UpdateData();

            return data;
        }
    }
}