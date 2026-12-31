using System.Reflection;
using DigimonWorld.Frontend.Common.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Common.Tests.DigiRadar;

[TestFixture]
public sealed class AreaGridTests
{
    private static readonly Dictionary<string, string[]> _areas = (Dictionary<string, string[]>)typeof(AreaGrid).GetField("_areas", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    [Test]
    public void Areas_ShouldBeCompleteGrids_WithEveryPlaceOnce()
    {
        // Assert
        foreach ((string area, string[] rows) in _areas)
        {
            string[][] cells = rows.Select(row => row.Split(' ')).ToArray();
            area.ShouldNotBeEmpty();
            cells.ShouldAllBe(row => row.Length == cells[0].Length && row.Length > 1);
            cells.SelectMany(row => row).ShouldAllBe(cell => cell == "-" || cell.Length >= 4);
            cells.SelectMany(row => row).Where(cell => cell != "-").ShouldBeUnique();
        }
    }

    [Test]
    public void Find_ShouldGiveThePositions_InTheOrderOfThePlaces()
    {
        // Act & Assert
        AreaGrid.Find("Native Forest", ["MAYO05", "MAYO01_2", "MAYO10"]).ShouldBe([(3, 3), (1, 0), (0, 1)]);
    }

    [TestCase(null, "MAYO01")]
    [TestCase("Unknown", "MAYO01")]
    [TestCase("Native Forest", "MOD01")]
    [TestCase("Native Forest", "-")]
    public void Find_ShouldLetTheDoorsDecide_WhenTheAreaOrAPlaceIsNotKnown(string? area, string place)
    {
        // Act & Assert
        AreaGrid.Find(area, ["MAYO01", place]).ShouldBeNull();
    }
}