using DigimonWorld.Frontend.WPF.Constants;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using Domain;
using Shared.Enums;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class CheatSheetPresetCommandTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [Test]
    public void FeedCommand_ShouldMaxTheHungerTimers_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.FeedCommand.Execute(null);

        // Assert
        sut.CareHungryTimer.Value.ShouldBe((int)CheatSheetInputInfo.HUNGRY_TIMER_MAX);
        sut.CareStarvationTimer.Value.ShouldBe((int)CheatSheetInputInfo.STARVATION_TIMER_MAX);
    }

    [Test]
    public void FullEnergyCommand_ShouldMaxTheEnergyLevel_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.FullEnergyCommand.Execute(null);

        // Assert
        sut.CareEnergyLevel.Value.ShouldBe((int)CheatSheetInputInfo.ENERGY_LEVEL_MAX);
    }

    [Test]
    public void FeedCommand_ShouldClearTheHungryState_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        MemoryValueViewModel hungry = sut.ConditionFlags.Single(flag => flag.Label == "Hungry");
        hungry.Value = true;

        // Act
        sut.FeedCommand.Execute(null);

        // Assert
        hungry.Value.ShouldBeFalse();
    }

    [Test]
    public void ClearVirusCommand_ShouldEmptyTheVirusBar_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.CareVirusBar.Value = 9;

        // Act
        sut.ClearVirusCommand.Execute(null);

        // Assert
        sut.CareVirusBar.Value.ShouldBe(0);
    }

    [Test]
    public void CleanSlateCommand_ShouldRemoveCareMistakes_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.ConditionCareMistakes.Value = 7;

        // Act
        sut.CleanSlateCommand.Execute(null);

        // Assert
        sut.ConditionCareMistakes.Value.ShouldBe(0);
    }

    [Test]
    public void MaxStatsCommand_ShouldMaxAllSixStats_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxStatsCommand.Execute(null);

        // Assert
        sut.StatHp.Value.ShouldBe((int)CheatSheetInputInfo.HP_MAX);
        sut.StatMp.Value.ShouldBe((int)CheatSheetInputInfo.MP_MAX);
        sut.StatOffense.Value.ShouldBe((int)CheatSheetInputInfo.OFFENSE_MAX);
        sut.StatDefense.Value.ShouldBe((int)CheatSheetInputInfo.DEFENSE_MAX);
        sut.StatSpeed.Value.ShouldBe((int)CheatSheetInputInfo.SPEED_MAX);
        sut.StatBrains.Value.ShouldBe((int)CheatSheetInputInfo.BRAINS_MAX);
    }

    [Test]
    public void HealCommand_ShouldFillCurrentHpAndMp_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.StatHp.Value = 500;
        sut.StatMp.Value = 300;
        sut.StatCurrentHp.Value = 1;
        sut.StatCurrentMp.Value = 1;

        // Act
        sut.HealCommand.Execute(null);

        // Assert
        sut.StatCurrentHp.Value.ShouldBe(500);
        sut.StatCurrentMp.Value.ShouldBe(300);
    }

    [Test]
    public void MaxHappinessCommand_ShouldMaxHappiness_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxHappinessCommand.Execute(null);

        // Assert
        sut.ConditionHappiness.Value.ShouldBe((int)CheatSheetInputInfo.HAPPINESS_MAX);
    }

    [Test]
    public void MaxDisciplineCommand_ShouldMaxDiscipline_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxDisciplineCommand.Execute(null);

        // Assert
        sut.ConditionDiscipline.Value.ShouldBe((int)CheatSheetInputInfo.DISCIPLINE_MAX);
    }

    [Test]
    public void MaxLivesCommand_ShouldMaxTheLives_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxLivesCommand.Execute(null);

        // Assert
        sut.ProfileLives.Value.ShouldBe((int)CheatSheetInputInfo.LIVES_MAX);
    }

    [Test]
    public void NewbornCommand_ShouldResetTheAge_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.TechnicalAgeInDays.Value = 40;

        // Act
        sut.NewbornCommand.Execute(null);

        // Assert
        sut.TechnicalAgeInDays.Value.ShouldBe(0);
    }

    [Test]
    public void TechniqueTypeCommands_ShouldNotThrow_WhenNoGameIsConnected()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act & Assert: an exception fails the test
        foreach (TechniqueCategoryViewModel group in sut.TechniqueGroups)
        {
            sut.LearnTechniqueTypeCommand.Execute(group);
            sut.ForgetTechniqueTypeCommand.Execute(group);
        }
    }

    [Test]
    public void TechniqueAndRecruitmentCommands_ShouldNotThrow_WhenNoGameIsConnected()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act & Assert: an exception fails the test
        sut.LearnAllTechniquesCommand.Execute(null);
        sut.ForgetAllTechniquesCommand.Execute(null);
        sut.RecruitAllCommand.Execute(null);
        sut.ClearRecruitmentsCommand.Execute(null);
    }

    [Test]
    public void MinBitsCommand_ShouldMinTheBits_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.TamerBits.Value = 500;

        // Act
        sut.MinBitsCommand.Execute(null);

        // Assert
        sut.TamerBits.Value.ShouldBe((int)CheatSheetInputInfo.BITS_MIN);
    }

    [Test]
    public void MaxBitsCommand_ShouldMaxTheBits_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxBitsCommand.Execute(null);

        // Assert
        sut.TamerBits.Value.ShouldBe((int)CheatSheetInputInfo.BITS_MAX);
    }

    [Test]
    public void MaxTamerLevelCommand_ShouldMaxTheLevel_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        sut.MaxTamerLevelCommand.Execute(null);

        // Assert
        sut.TamerLevel.Value.ShouldBe((int)CheatSheetInputInfo.TAMER_LEVEL_MAX);
    }

    [Test]
    public void MinTamerLevelCommand_ShouldMinTheLevel_WhenExecuted()
    {
        // Arrange
        using CheatSheetViewModel sut = new();
        sut.TamerLevel.Value = 5;

        // Act
        sut.MinTamerLevelCommand.Execute(null);

        // Assert
        sut.TamerLevel.Value.ShouldBe((int)CheatSheetInputInfo.TAMER_LEVEL_MIN);
    }

    [Test]
    public void EvolutionTargetOptions_ShouldListThePossibleEvolutions_WhenDigimonIsARookie()
    {
        // Arrange
        UserDigimon.Instance.Set(DigimonName.Agumon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        // Act
        using CheatSheetViewModel sut = new();

        // Assert
        sut.EvolutionTargetOptions.Select(option => option.Name).ShouldContain("Greymon");
        sut.SelectedEvolutionTarget.ShouldNotBeNull();
    }

    [Test]
    public void IdealWeightCommand_ShouldSetTheWeightOfTheChosenEvolution_WhenExecuted()
    {
        // Arrange
        UserDigimon.Instance.Set(DigimonName.Agumon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        using CheatSheetViewModel sut = new();
        sut.SelectedEvolutionTarget = sut.EvolutionTargetOptions.Single(option => option.Name == "Greymon");

        // Act
        sut.IdealWeightCommand.Execute(null);

        // Assert
        sut.ProfileWeight.Value.ShouldBe(sut.SelectedEvolutionTarget.Criteria.Weight.WeightTarget);
    }

    [Test]
    public void ReadyToEvolveCommand_ShouldMeetTheRequirementsOfTheChosenEvolution_WhenExecuted()
    {
        // Arrange
        UserDigimon.Instance.Set(DigimonName.Agumon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        using CheatSheetViewModel sut = new();
        sut.SelectedEvolutionTarget = sut.EvolutionTargetOptions.Single(option => option.Name == "Greymon");
        sut.ConditionCareMistakes.Value = 9;
        sut.ConditionDiscipline.Value = 10;
        sut.StatOffense.Value = 150;
        sut.StatDefense.Value = 0;
        sut.StatSpeed.Value = 0;
        sut.StatBrains.Value = 0;

        // Act
        sut.ReadyToEvolveCommand.Execute(null);

        // Assert
        sut.StatOffense.Value.ShouldBe(150);
        sut.StatDefense.Value.ShouldBe(100);
        sut.StatSpeed.Value.ShouldBe(100);
        sut.StatBrains.Value.ShouldBe(100);
        sut.ConditionCareMistakes.Value.ShouldBe(1);
        sut.ConditionDiscipline.Value.ShouldBe(90);
        sut.ProfileWeight.Value.ShouldBe(30);
        sut.TechnicalEvolutionAgeInHours.Value.ShouldBe(72);
    }
}
