using DigimonWorld.Frontend.Common.CheatSheet;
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

    [Test]
    public void ToggleText_ShouldSayWhatTheButtonDoes_WhenTheLastOneChanges()
    {
        // Arrange
        SetupBuilder setup = new(true, false);
        (setup.Sut.ToggleText, setup.Sut.ToggleTooltip).ShouldBe(("Recruit all of Native Forest", "Click to recruit everyone in Native Forest."));

        // Act
        setup.Sut.ShouldTellEveryChange(() => setup.Sut.Recruitments[1].Value = true);

        // Assert
        (setup.Sut.ToggleText, setup.Sut.ToggleTooltip).ShouldBe(("Clear all of Native Forest", "Click to clear everyone in Native Forest."));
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
