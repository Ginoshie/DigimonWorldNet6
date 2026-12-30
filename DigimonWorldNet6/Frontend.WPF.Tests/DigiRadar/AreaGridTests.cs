using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class AreaGridTests
{
    [Test]
    public void Find_ShouldGiveThePositions_WhenTheAreaHasAGrid()
    {
        // Act & Assert: the floors of the Toy Mansion are above the square.
        AreaGrid.Find("Toy Town", ["OMOC01", "OMOC04", "OMOC08", "OMOC02"]).ShouldBe([(1, 5), (1, 4), (1, 0), (0, 5)]);
    }

    [Test]
    public void Find_ShouldGiveNothing_WhenTheAreaOrOneOfItsPlacesIsNotKnown()
    {
        // Act & Assert
        AreaGrid.Find("Misty Trees", ["MIST01"]).ShouldBeNull();
        AreaGrid.Find("Toy Town", ["OMOC01", "OTHER"]).ShouldBeNull();
        AreaGrid.Find(null, []).ShouldBeNull();
    }
}