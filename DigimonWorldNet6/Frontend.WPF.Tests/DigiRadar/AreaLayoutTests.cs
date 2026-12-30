using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class AreaLayoutTests
{
    [Test]
    public void Create_ShouldFollowTheDoors_WhenTheyFitInAGrid()
    {
        // Act: the second place is on the right of the first one, the third one below that, and the fourth one on the left of the first one.
        IReadOnlyList<(int Column, int Row)> positions = AreaLayout.Create(4, [(0, 1, 1, 0), (1, 2, 0, 1), (0, 3, -1, 0)]);

        // Assert
        positions.ShouldBe([(1, 0), (2, 0), (2, 1), (0, 0)]);
    }

    [Test]
    public void Create_ShouldGiveEveryPlaceItsOwnPosition_WhenDoorsHaveTheSameDirectionOrAreNotKnown()
    {
        // Act
        IReadOnlyList<(int Column, int Row)> positions = AreaLayout.Create(16, [(0, 1, 1, 0), (0, 2, 1, 0), (0, 3, 1, 0), (3, 4, 0, 0)]);

        // Assert
        positions.Distinct().Count().ShouldBe(16);
        positions.ShouldAllBe(position => position.Column >= 0 && position.Column < AreaLayout.MAXIMUM_COLUMNS && position.Row >= 0 && position.Row < AreaLayout.MAXIMUM_ROWS);
    }

    [Test]
    public void Create_ShouldGiveNothing_WhenThereAreNoPlaces()
    {
        // Act & Assert
        AreaLayout.Create(0, []).ShouldBeEmpty();
    }
}