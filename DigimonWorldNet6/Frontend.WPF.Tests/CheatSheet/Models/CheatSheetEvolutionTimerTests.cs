using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using Domain;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class CheatSheetEvolutionTimerTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown() => SynchronizationContext.SetSynchronizationContext(null);

    [TestCase(DigimonName.Botamon, 6)]
    [TestCase(DigimonName.Koromon, 24)]
    [TestCase(DigimonName.Agumon, 72)]
    [TestCase(DigimonName.Greymon, 144)]
    public void ReadyEvolutionTimerCommand_ShouldSetTheStageThreshold_WhenDigimonIsInThatStage(DigimonName digimon, int expectedHours)
    {
        // Arrange
        UserDigimon.Instance.Set(digimon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        using CheatSheetViewModel sut = new();
        sut.TechnicalEvolutionAgeInHours.Value = 1;

        // Act
        sut.ReadyEvolutionTimerCommand.Execute(null);

        // Assert
        sut.TechnicalEvolutionAgeInHours.Value.ShouldBe(expectedHours);
    }

    [Test]
    public void ReadyEvolutionTimerCommand_ShouldLeaveTheTimer_WhenDigimonIsUltimate()
    {
        // Arrange
        UserDigimon.Instance.Set(DigimonName.MetalGreymon, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        using CheatSheetViewModel sut = new();
        sut.TechnicalEvolutionAgeInHours.Value = 5;

        // Act
        sut.ReadyEvolutionTimerCommand.Execute(null);

        // Assert
        sut.TechnicalEvolutionAgeInHours.Value.ShouldBe(5);
    }
}
