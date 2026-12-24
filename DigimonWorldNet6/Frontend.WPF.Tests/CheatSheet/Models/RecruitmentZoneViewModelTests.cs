using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
public sealed class RecruitmentZoneViewModelTests
{
    [Test]
    public void ToggleCommand_ShouldRecruitEveryone_WhenNotEveryoneIsRecruited()
    {
        // Arrange
        SetupBuilder setup = new(true, false, false);

        // Act
        setup.Sut.ToggleCommand.Execute(null);

        // Assert
        setup.Recruited.ShouldBe([true, true, true]);
    }

    [Test]
    public void ToggleCommand_ShouldClearEveryone_WhenEveryoneIsRecruited()
    {
        // Arrange
        SetupBuilder setup = new(true, true, true);

        // Act
        setup.Sut.ToggleCommand.Execute(null);

        // Assert
        setup.Recruited.ShouldBe([false, false, false]);
    }

    private sealed class SetupBuilder
    {
        public SetupBuilder(params bool[] initial)
        {
            Recruited = initial;
            Sut = new RecruitmentZoneViewModel("Native Forest", initial
                .Select((_, index) => new MemoryValueViewModel($"Digimon {index}", () => Recruited[index], value => Recruited[index] = value))
                .ToList());
        }

        public bool[] Recruited { get; }

        public RecruitmentZoneViewModel Sut { get; }
    }
}
