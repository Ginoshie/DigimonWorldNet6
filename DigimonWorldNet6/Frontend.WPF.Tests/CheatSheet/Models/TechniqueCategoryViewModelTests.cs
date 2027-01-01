using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
public sealed class TechniqueCategoryViewModelTests
{
    [Test]
    public void ToggleCommand_ShouldLearnEverything_WhenNotEveryTechniqueIsLearned()
    {
        // Arrange
        SetupBuilder setup = new(true, false, false);

        // Act
        setup.Sut.ToggleCommand.Execute(null);

        // Assert
        setup.Learned.ShouldBe([true, true, true]);
    }

    [Test]
    public void ToggleCommand_ShouldForgetEverything_WhenEveryTechniqueIsLearned()
    {
        // Arrange
        SetupBuilder setup = new(true, true, true);

        // Act
        setup.Sut.ToggleCommand.Execute(null);

        // Assert
        setup.Learned.ShouldBe([false, false, false]);
    }

    [Test]
    public void ToggleText_ShouldSayWhatTheButtonDoes_WhenTheLastOneChanges()
    {
        // Arrange
        SetupBuilder setup = new(true, false);
        (setup.Sut.ToggleText, setup.Sut.ToggleTooltip).ShouldBe(("Learn all Fire", "Click to learn every Fire technique."));

        // Act
        setup.Sut.ShouldTellEveryChange(() => setup.Sut.Techniques[1].Value = true);

        // Assert
        (setup.Sut.ToggleText, setup.Sut.ToggleTooltip).ShouldBe(("Forget all Fire", "Click to forget every Fire technique."));
    }

    private sealed class SetupBuilder
    {
        public SetupBuilder(params bool[] initial)
        {
            Learned = initial;
            Sut = new TechniqueCategoryViewModel("Fire", initial
                .Select((_, index) => new MemoryValueViewModel($"Technique {index}", () => Learned[index], value => Learned[index] = value))
                .ToList());
        }

        public bool[] Learned { get; }

        public TechniqueCategoryViewModel Sut { get; }
    }
}
