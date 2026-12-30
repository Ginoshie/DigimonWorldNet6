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
}