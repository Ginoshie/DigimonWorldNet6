using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class SharedSpotsTests
{
    private const double MAP_SIZE = 400;

    [Test]
    public void Spread_ShouldPutIconsInACircle_WhenTheyShareASpot()
    {
        // Arrange
        MapPoint spot = new(200, 200);

        // Act
        (List<MapPoint> icons, List<SharedSpot> spots) = SharedSpots.Spread(Enumerable.Repeat((spot, false), 6).ToList(), MAP_SIZE, MAP_SIZE);

        // Assert
        spots.Single().Position.ShouldBe(spot);
        icons.Select(icon => Math.Round((icon - spot).Length)).Distinct().ShouldBe([63]);
        ShouldNotOverlap(icons);
    }

    [Test]
    public void Spread_ShouldKeepTheCircleOnTheMap_WhenTheSpotIsInACorner()
    {
        // Arrange
        MapPoint spot = new(390, 390);

        // Act
        (List<MapPoint> icons, List<SharedSpot> spots) = SharedSpots.Spread(Enumerable.Repeat((spot, false), 3).ToList(), MAP_SIZE, MAP_SIZE);

        // Assert: the marker stays at the real place.
        spots.Single().Position.ShouldBe(spot);
        icons.ShouldAllBe(icon => icon.X >= 17 && icon.X <= 383 && icon.Y >= 17 && icon.Y <= 383);
        ShouldNotOverlap(icons);
    }

    [Test]
    public void Spread_ShouldOnlyPushIconsApart_WhenTheyPartlyOverlap()
    {
        // Act
        (List<MapPoint> icons, List<SharedSpot> spots) = SharedSpots.Spread([(new MapPoint(100, 100), false), (new MapPoint(120, 100), false), (new MapPoint(300, 300), false)], MAP_SIZE, MAP_SIZE);

        // Assert
        spots.ShouldBeEmpty();
        icons.ShouldBe([new MapPoint(93, 100), new MapPoint(127, 100), new MapPoint(300, 300)]);
    }

    [TestCase(true, 0.5)]
    [TestCase(false, 1)]
    public void Spread_ShouldFadeWhatBelongsToWhoIsNotThere_WhenTheyShareASpot(bool isOtherGone, double expectedDot)
    {
        // Arrange
        MapPoint position = new(200, 200);

        // Act
        SharedSpot spot = SharedSpots.Spread([(position, true), (position, isOtherGone)], MAP_SIZE, MAP_SIZE).Spots.Single();

        // Assert: the first one is on the left, and its line stops just before the icon.
        spot.DotOpacity.ShouldBe(expectedDot);
        (spot.Lines.Length == 0).ShouldBe(isOtherGone);
        Rect fadedLines = Geometry.Parse(spot.FadedLines).Bounds;
        fadedLines.Contains(new Point(position.X, position.Y)).ShouldBe(isOtherGone);
        fadedLines.Left.ShouldBe(position.X - 32 + ScreenRows.DIGIMON_ICON_SIZE / 2 + 3, 0.1);
    }

    private static void ShouldNotOverlap(List<MapPoint> icons)
    {
        foreach ((int index, MapPoint icon) in icons.Index())
        {
            icons.Skip(index + 1).ShouldAllBe(other => (other - icon).Length > ScreenRows.DIGIMON_ICON_SIZE - 1);
        }
    }
}