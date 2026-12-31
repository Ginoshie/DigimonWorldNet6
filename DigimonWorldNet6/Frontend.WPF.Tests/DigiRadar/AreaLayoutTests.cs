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

    [Test]
    public void Create_ShouldFollowTheDoors_WhenTheyAreOnlyKnownFromTheOtherSide()
    {
        // Act: every place is behind a door of a later one.
        IReadOnlyList<(int Column, int Row)> positions = AreaLayout.Create(4, [(1, 0, 1, 0), (2, 1, 0, -1), (3, 2, -1, 0)]);

        // Assert
        positions.ShouldBe([(1, 0), (0, 0), (0, 1), (1, 1)]);
    }

    [Test]
    public void Create_ShouldFollowTheMainDirection_WhenADoorIsNotExactlyInTheMiddle()
    {
        // Act & Assert
        AreaLayout.Create(3, [(0, 1, 1, 0.2), (1, 2, 0.2, 1)]).ShouldBe([(0, 0), (1, 0), (1, 1)]);
        AreaLayout.Create(3, [(0, 1, 0.5, 0.5), (1, 2, 0.5, -0.5)]).ShouldBe([(0, 0), (1, 1), (2, 0)]);
    }

    [Test]
    public void Create_ShouldNotPutAPlaceBetweenTwoOthers_WhenThoseAreConnected()
    {
        // Act: all three doors say "to the right", but then the way from the first to the last one goes behind the second one.
        IReadOnlyList<(int Column, int Row)> positions = AreaLayout.Create(3, [(0, 1, 1, 0), (1, 2, 1, 0), (0, 2, 1, 0)]);

        // Assert
        positions.ShouldBe([(0, 1), (1, 1), (1, 0)]);
    }

    [Test]
    public void Create_ShouldCloseTheCircle_WhenTheLastPlaceLeadsToTheFirst()
    {
        // Act & Assert
        AreaLayout.Create(6, [(0, 1, 1, 0), (1, 2, 1, 0), (2, 3, 0, 1), (3, 4, -1, 0), (4, 5, -1, 0), (5, 0, 0, -1)])
            .ShouldBe([(0, 0), (1, 0), (2, 0), (2, 1), (1, 1), (0, 1)]);
    }

    [Test]
    public void Create_ShouldKeepPlacesTogether_WhenTheirDirectionOrConnectionIsNotKnown()
    {
        // Act
        IReadOnlyList<(int Column, int Row)> withoutDirection = AreaLayout.Create(4, [(0, 1, 0, 0), (1, 2, 0, 0), (2, 3, 0, 0)]);
        IReadOnlyList<(int Column, int Row)> withoutConnection = AreaLayout.Create(5, [(0, 1, 1, 0)]);

        // Assert
        withoutDirection.ShouldBe([(0, 1), (1, 1), (1, 0), (0, 0)]);
        withoutConnection.ShouldBe([(0, 1), (1, 1), (1, 0), (2, 1), (1, 2)]);
    }

    [Test]
    public void Create_ShouldBendTheLine_WhenThereAreMorePlacesThanRows()
    {
        // Act & Assert
        AreaLayout.Create(5, [(0, 1, 0, 1), (1, 2, 0, 1), (2, 3, 0, 1), (3, 4, 0, 1)]).ShouldBe([(1, 0), (1, 1), (1, 2), (1, 3), (0, 3)]);
    }

    [Test]
    public void Create_ShouldFindThePositionsThatFitBest_WhenTheAreaHasSideRoads()
    {
        // Act & Assert
        AreaLayout.Create(7, [(0, 1, 1, 0), (1, 2, 0, 1), (1, 3, 1, 0), (3, 4, 0.5, 0.4), (4, 5, 0, 0), (2, 6, -1, 0.1)])
            .ShouldBe([(0, 0), (1, 0), (1, 1), (2, 0), (3, 1), (2, 1), (0, 1)]);
    }
}