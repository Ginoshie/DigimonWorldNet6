using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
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
