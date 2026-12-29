using System.Windows;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class RouteLineTests
{
    // The Digimon walks to its route first.
    [TestCase("0,0", "50,0 90,0", 0, "0,0 50,0 90,0 50,0")]
    [TestCase("0,0", "50,0 90,0", 1, "0,0 90,0 50,0 90,0")]
    // It is already on its route.
    [TestCase("50,5", "50,0 90,0", 0, "50,0 90,0 50,0")]
    [TestCase("70,0", "50,0 90,0 90,40", 0, "50,0 90,0 90,40 50,0")]
    public void Create_ShouldStartAtTheDigimon_WhenItIsNotOnItsRoute(string place, string route, int first, string expected)
    {
        // Act & Assert
        RouteLine.Create(Point.Parse(place), PointCollection.Parse(route).ToList(), first, 1, 0).ShouldBe(PointCollection.Parse(expected));
    }

    [TestCase("0,0 90,0", 0, "0,-4 90,-4 0,-4", "0,4 90,4 0,4")]
    [TestCase("0,0 90,0", 1, "90,-4 0,-4 90,-4", "90,4 0,4 90,4")]
    [TestCase("0,0 90,0 90,90 90,0", 0, "0,-4 94,-4 94,90 94,-4 0,-4", "0,4 86,4 86,90 86,4 0,4")]
    [TestCase("0,0 90,0 90,90 0,90", 0, "-4,-4 94,-4 94,94 -4,94 -4,-4", "4,4 86,4 86,86 4,86 4,4")]
    public void Create_ShouldPutLinesNextToEachOther_WhenTwoDigimonShareARoute(string route, int first, string expectedLine, string expectedOther)
    {
        // Arrange
        List<Point> points = PointCollection.Parse(route).ToList();

        // Act & Assert
        ShouldBeClose(RouteLine.Create(points[first], points, first, 2, 0), expectedLine);
        ShouldBeClose(RouteLine.Create(points[first], points, first, 2, 1), expectedOther);
    }

    private static void ShouldBeClose(IReadOnlyList<Point> line, string expected)
    {
        PointCollection points = PointCollection.Parse(expected);
        line.Count.ShouldBe(points.Count);
        line.Zip(points).ShouldAllBe(pair => (pair.First - pair.Second).Length < 0.01);
    }
}