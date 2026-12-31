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

    // The first number of icons share the spot.
    [TestCase(new double[] { 200, 150, 200, 150, 200, 150 }, new[] { 168, 150, 216, 122.3, 216, 177.7 }, TestName = "Spread_ShouldStartOnTheLeft_WhenThereIsRoom")]
    [TestCase(new double[] { 200, 150, 200, 150, 200, 150, 60, 150 }, new[] { 168, 150, 216, 122.3, 216, 177.7, 60, 150 }, TestName = "Spread_ShouldStartOnTheLeft_WhenAnotherIconIsFarAway")]
    [TestCase(new double[] { 200, 150, 200, 150, 200, 150, 150, 150 }, new[] { 184, 122.3, 232, 150, 184, 177.7, 150, 150 }, TestName = "Spread_ShouldTurnTheCircle_WhenAnotherIconIsClose")]
    [TestCase(new double[] { 200, 150, 200, 150, 150, 150 }, new double[] { 176, 150, 232, 150, 142, 150 }, TestName = "Spread_ShouldNotTurnTwoIcons_WhenAnotherIconIsClose")]
    [TestCase(new double[] { 5, 5, 5, 5 }, new double[] { 17, 17, 81, 17 }, TestName = "Spread_ShouldOnlyMoveTwoIconsToTheSide_WhenTheSpotIsInACorner")]
    [TestCase(new double[] { 395, 295, 395, 295, 395, 295, 395, 295 }, new double[] { 299, 241, 341, 199, 383, 241, 341, 283 }, TestName = "Spread_ShouldMoveTheWholeCircle_WhenTheSpotIsInACorner")]
    [TestCase(new double[] { 100, 100, 110, 100, 120, 100 }, new[] { 76.2, 100, 143.9, 100, 109.9, 100 }, TestName = "Spread_ShouldMakeRoom_WhenMoreIconsOverlap")]
    [TestCase(new[] { 100, 100, 133.4, 100, 100, 200, 133.6, 200 }, new[] { 99.7, 100, 133.7, 100, 100, 200, 133.6, 200 }, TestName = "Spread_ShouldLeaveIconsInPlace_WhenTheyOverlapLessThanHalfAPixel")]
    [TestCase(new[] { 100, 100.4, 100, 100.4, 100, 100.6 }, new[] { 66.3, 100.4, 133.9, 100.4, 99.9, 100.6 }, TestName = "Spread_ShouldKeepAnotherIconInTheMiddle_WhenItIsAlmostOnTheSpot")]
    [TestCase(new[] { 100, 100.4, 100, 100.6 }, new[] { 100, 83.5, 100, 117.5 }, TestName = "Spread_ShouldPushIconsApartInTheirOwnDirection_WhenTheyAreAlmostOnOneSpot")]
    public void Spread_ShouldGiveEveryIconItsPlace(double[] icons, double[] expected)
    {
        // Act
        List<MapPoint> result = SharedSpots.Spread(icons.Chunk(2).Select(icon => (new MapPoint(icon[0], icon[1]), false)).ToList(), 400, 300).Icons;

        // Assert
        result.SelectMany(icon => new[] { icon.X, icon.Y }).ShouldBe(expected, 0.06);
    }
}