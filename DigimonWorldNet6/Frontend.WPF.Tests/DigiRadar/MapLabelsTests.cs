using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class MapLabelsTests
{
    private const double MAP_SIZE = 400;

    private readonly MapLabelsViewModelComponent _sut = new();

    [SetUp]
    public void SetUp()
    {
        _sut.Highlight(null);
        _sut.SetItems([], false);
        _sut.Place([], MAP_SIZE, MAP_SIZE);
    }

    [Test]
    [CancelAfter(5000)]
    public void Place_ShouldPutLabelsAroundTheIcon_WhenItemsLieOnTheSameSpot()
    {
        // Arrange: this place is not a round number, which made the search go on forever.
        _sut.SetItems([("Meat", 100.1, 100.3), ("Steak", 100.1, 100.3), ("Off. Disk", 100.1, 100.3)], true);

        // Act
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Assert
        _sut.Labels.Select(label => label.Top).ShouldBe([113.3, 70.3, 91.8], 0.1);
        _sut.Labels[2].Left.ShouldBe(100.1 + 13 + _sut.Labels[2].Width / 2, 0.1);
    }

    [Test]
    public void Place_ShouldKeepLabelsOnTheMap_WhenIconsAreInItsCorners()
    {
        // Arrange
        _sut.SetItems([("Happymushrm", 13, 13), ("Digimushrm", 387, 387)], true);

        // Act
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Assert: 5 pixels from the edge, and the second one is above its icon.
        (_sut.Labels[0].Left - _sut.Labels[0].Width / 2).ShouldBe(5, 0.01);
        (_sut.Labels[1].Left + _sut.Labels[1].Width / 2).ShouldBe(MAP_SIZE - 5, 0.01);
        _sut.Labels[1].Top.ShouldBe(357, 0.1);
    }

    [Test]
    public void Place_ShouldKeepTheLabelOfAMissingDigimonInPlace_WhenAnotherOneWalksPast()
    {
        // Arrange: the one that walks is first in the list, just like in the game.
        DigimonMarker walking = new(new MapLabel("Tsunomon", "Tsunomon") { IconSize = ScreenRows.DIGIMON_ICON_SIZE }, null) { Left = 200, Top = 40 };
        DigimonMarker missing = new(new MapLabel("Bakemon", "Bakemon") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, Opacity = ScreenRows.NOT_HERE_OPACITY }, null) { Left = 200, Top = 200, StandsStill = true };
        HashSet<double> tops = [];

        // Act
        for (int top = 40; top <= 360; top++)
        {
            walking.Top = top;
            _sut.Place([walking, missing], MAP_SIZE, MAP_SIZE);
            tops.Add(missing.Label.Top);
        }

        // Assert
        tops.ShouldBe([217]);
    }

    [TestCase(365, 378)]
    [TestCase(366, 336)]
    public void Place_ShouldOnlyPutLabelsBelow_WhenTheyStayAwayFromTheBottom(double iconTop, double expectedTop)
    {
        // Arrange
        _sut.SetItems([("Meat", 100, iconTop)], true);

        // Act
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Assert
        _sut.Labels[0].Top.ShouldBe(expectedTop);
    }

    [Test]
    public void Place_ShouldNotCoverTheIconOfAnItem_WhenItIsRightBelow()
    {
        // Arrange
        _sut.SetItems([("Meat", 100, 100), ("Steak", 100, 125)], true);

        // Act
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Assert: above its own icon is the nearest free place.
        _sut.Labels[0].Top.ShouldBe(70);
    }

    [Test]
    public void Place_ShouldKeepTheLabelOnItsSide_WhenADigimonWalksInCirclesNextToAnotherLabel()
    {
        // Arrange
        _sut.SetItems([("Meat", 200, 200)], true);
        DigimonMarker marker = new(new MapLabel("Betamon", "Betamon") { IconSize = 34, IsShown = true }, null);
        List<double> offsets = [];

        // Act: the right side of its circle is so close to the item that the label does not fit below it there.
        for (int step = 0; step < 100; step++)
        {
            marker.Left = 150 + 20 * Math.Cos(step * Math.Tau / 25);
            marker.Top = 200 + 10 * Math.Sin(step * Math.Tau / 25);
            _sut.Place([marker], MAP_SIZE, MAP_SIZE);
            offsets.Add(Math.Round(marker.Label.Top - marker.Top, 3));
        }

        // Assert: it found a place during the first round, and keeps it.
        offsets.Skip(25).Distinct().ShouldHaveSingleItem();
    }

    [Test]
    public void Place_ShouldPutTheLabelBackNextToTheIcon_WhenThereIsRoomAgain()
    {
        // Arrange: a label that has to go further away, because its icon is between other labels.
        _sut.SetItems([("Meat", 200, 162), ("Steak", 200, 238)], true);
        DigimonMarker marker = new(new MapLabel("Betamon", "Betamon") { IconSize = 34, IsShown = true }, null) { Left = 200, Top = 200 };
        _sut.Place([marker], MAP_SIZE, MAP_SIZE);
        Math.Abs(marker.Label.Offset!.Value).ShouldBeGreaterThan(34);

        // Act
        marker.Left = 60;
        _sut.Place([marker], MAP_SIZE, MAP_SIZE);

        // Assert
        marker.Label.Offset.ShouldBe(-34);
    }

    [Test]
    public void Highlight_ShouldOnlyMarkTheLabelsOfThatName_WhenLabelsAreHidden()
    {
        // Arrange
        _sut.SetItems([("Meat", 100, 100), ("Meat", 200, 200), ("Steak", 300, 300)], false);
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Act
        _sut.Highlight("Meat");

        // Assert
        _sut.Labels.Select(label => label.IsHighlighted).ShouldBe([true, true, false]);
        _sut.Labels.ShouldAllBe(label => !label.IsShown);

        _sut.Highlight(null);
        _sut.Labels.ShouldAllBe(label => !label.IsHighlighted);
    }

    [Test]
    public void SetItems_ShouldKeepTheLabels_WhenNothingChanged()
    {
        // Arrange
        _sut.SetItems([("Meat", 100, 100)], true);
        _sut.Place([], MAP_SIZE, MAP_SIZE);
        MapLabel label = _sut.Labels[0];

        // Act
        _sut.SetItems([("Meat", 100, 100)], false);
        _sut.Place([], MAP_SIZE, MAP_SIZE);

        // Assert
        _sut.Labels.ShouldHaveSingleItem().ShouldBeSameAs(label);
        label.IsShown.ShouldBeFalse();
    }

    [Test]
    public void Place_ShouldMoveTheLabelToTheSide_WhenThereIsNoRoomAroundTheIcon()
    {
        // Arrange: other icons that stand still are on every side of the one in the middle.
        List<DigimonMarker> markers = new[] { (200, 200), (200, 162), (200, 238), (150, 200), (250, 200) }
            .Select((place, index) => new DigimonMarker(new MapLabel($"Digimon {index}", $"Digimon {index}") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, IsShown = index == 0 }, null) { Left = place.Item1, Top = place.Item2, StandsStill = true })
            .ToList();

        // Act
        _sut.Place(markers, MAP_SIZE, MAP_SIZE);

        // Assert: it covers none of the icons, and is still close to its own.
        MapLabel label = markers[0].Label;
        markers.ShouldAllBe(marker => Math.Abs(marker.Left - label.Left) >= label.Width / 2 + 15 - 0.1 || label.Top >= marker.Top + 15 - 0.1 || label.Top + 17 <= marker.Top - 15 + 0.1);
        Math.Abs(label.Top + 8.5 - 200).ShouldBeLessThan(60);
        label.Left.ShouldNotBe(200);
    }

    [Test]
    public void Place_ShouldNotCoverTheDot_WhenDigimonShareASpot()
    {
        // Arrange: the dot is where the label would be.
        DigimonMarker marker = new(new MapLabel("Bakemon", "Bakemon") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, IsShown = true }, null) { Left = 200, Top = 200, StandsStill = true };

        // Act
        _sut.Place([marker], MAP_SIZE, MAP_SIZE, [new SharedSpot(new MapPoint(200, 225), [])]);

        // Assert
        marker.Label.Top.ShouldBe(166);
    }

    // Of every Digimon the middle of its icon, and then of every label the middle and the top. All of them stand still.
    [TestCase(new double[] { 200, 150, 200, 112, 200, 188, 150, 150, 250, 150 }, new[] { 252, 167, 200, 78, 200, 205, 97.89, 141.5, 302.11, 141.5 }, TestName = "Place_ShouldMoveOnlyTheLabelInTheMiddle_WhenIconsAreAroundIt")]
    [TestCase(new double[] { 200, 90, 200, 124, 200, 158, 200, 192 }, new[] { 200, 56, 252.11, 115.5, 252.11, 149.5, 200, 209 }, TestName = "Place_ShouldPutLabelsOnTheRight_WhenIconsAreBelowEachOther")]
    [TestCase(new double[] { 383, 90, 383, 124, 383, 158 }, new[] { 359.89, 56, 330.89, 115.5, 359.89, 175 }, TestName = "Place_ShouldPutLabelsOnTheLeft_WhenIconsAreAtTheRightEdge")]
    [TestCase(new double[] { 17, 90, 17, 124, 17, 158 }, new[] { 40.11, 56, 69.11, 115.5, 40.11, 175 }, TestName = "Place_ShouldPutLabelsOnTheRight_WhenIconsAreAtTheLeftEdge")]
    [TestCase(new double[] { 100, 283, 134, 283, 168, 283, 202, 283 }, new[] { 100, 249, 172, 251, 172, 233, 254.11, 274.5 }, TestName = "Place_ShouldStackLabels_WhenIconsAreAtTheBottom")]
    [TestCase(new double[] { 100, 17, 134, 17, 168, 17 }, new[] { 100, 34, 172, 32, 220.11, 8.5 }, TestName = "Place_ShouldStackLabels_WhenIconsAreAtTheTop")]
    [TestCase(new double[] { 100, 100, 136, 100, 172, 100, 100, 136, 136, 136, 172, 136, 100, 172, 136, 172, 172, 172 },
        new[] { 100, 66, 172, 68, 224.11, 91.5, 47.89, 127.5, 136, 187, 224.11, 127.5, 47.89, 163.5, 136, 204, 224.11, 163.5 }, TestName = "Place_ShouldPutLabelsAroundTheGroup_WhenIconsAreInAGrid")]
    public void Place_ShouldGiveEveryLabelItsPlace(double[] icons, double[] expected)
    {
        // Arrange
        List<DigimonMarker> markers = icons.Chunk(2)
            .Select((icon, index) => new DigimonMarker(new MapLabel($"Digimon {index}", $"Digimon {index}") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, IsShown = true }, null) { Left = icon[0], Top = icon[1], StandsStill = true })
            .ToList();

        // Act
        _sut.Place(markers, MAP_SIZE, 300);

        // Assert
        _sut.Labels.SelectMany(label => new[] { label.Left, label.Top }).ShouldBe(expected, 0.02);
        _sut.Labels.ShouldAllBe(label => Math.Abs(label.Width - 70.23) < 0.05);
    }

    [Test]
    public void Place_ShouldGiveEveryLabelItsPlace_WhenManyItemsLieOnTheSameSpot()
    {
        // Arrange
        _sut.SetItems([("Meat", 200, 150), ("Steak", 200, 150), ("Off. Disk", 200, 150), ("Chip", 200, 150), ("Radish", 200, 150)], true);

        // Act
        _sut.Place([], MAP_SIZE, 300);

        // Assert
        _sut.Labels.SelectMany(label => new[] { label.Left, label.Top }).ShouldBe([200, 163, 200, 120, 244.03, 141.5, 166.79, 141.5, 250, 173], 0.02);
    }

    [Test]
    public void Place_ShouldPutTheLabelBesideTheIcon_WhenDotsAreAboveAndBelowIt()
    {
        // Arrange
        DigimonMarker marker = new(new MapLabel("Digimon 0", "Digimon 0") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, IsShown = true }, null) { Left = 200, Top = 150, StandsStill = true };

        // Act
        _sut.Place([marker], MAP_SIZE, 300, [new SharedSpot(new MapPoint(200, 175), []), new SharedSpot(new MapPoint(200, 125), [])]);

        // Assert
        (marker.Label.Left, marker.Label.Top).ShouldBe((marker.Left + (34 + marker.Label.Width) / 2, 141.5));
    }

    [Test]
    public void Place_ShouldLetTheLabelsOfWalkingDigimonMakeWay_WhenItemsLieNextToThem()
    {
        // Arrange
        _sut.SetItems([("Meat", 200, 150), ("Steak", 215, 170)], true);
        List<DigimonMarker> markers = new[] { (190, 140), (195, 145) }
            .Select((place, index) => new DigimonMarker(new MapLabel($"Digimon {index}", $"Digimon {index}") { IconSize = ScreenRows.DIGIMON_ICON_SIZE, IsShown = true }, null) { Left = place.Item1, Top = place.Item2 })
            .ToList();

        // Act
        _sut.Place(markers, MAP_SIZE, 300);
        _sut.Place(markers, MAP_SIZE, 300);

        // Assert
        _sut.Labels.SelectMany(label => new[] { label.Left, label.Top }).ShouldBe([200, 120, 215, 183, 190, 103, 195, 86], 0.02);
    }
}