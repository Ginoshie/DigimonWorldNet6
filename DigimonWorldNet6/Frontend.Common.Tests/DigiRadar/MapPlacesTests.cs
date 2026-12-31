using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Configuration;
using Shouldly;

namespace Frontend.Common.Tests.DigiRadar;

[TestFixture]
public sealed class MapPlacesTests
{
    private const double MAP_WIDTH = 800;
    private const double MAP_HEIGHT = 600;

    private readonly DigiRadarConfig _config = new();

    [TestCase(0, 0, 400, 300)]
    [TestCase(100, 50, 600, 200)]
    [TestCase(-100, -50, 200, 400)]
    public void FindOnMap_ShouldPutTheIconWhereTheDigimonStands(int x, int z, double left, double top)
    {
        // Act
        List<(MapDigimon Digimon, double Left, double Top)> result = Find([Create("Agumon", x, z)]).Digimon;

        // Assert
        (MapDigimon _, double foundLeft, double foundTop) = result.ShouldHaveSingleItem();
        (foundLeft, foundTop).ShouldBe((left, top));
    }

    // The picture is 400 wide and 300 high, and its middle is at 0, 0.
    [TestCase(264, 0, true)]
    [TestCase(265, 0, false)]
    [TestCase(-264, 0, true)]
    [TestCase(-265, 0, false)]
    [TestCase(0, 214, true)]
    [TestCase(0, 215, false)]
    [TestCase(0, -214, true)]
    [TestCase(0, -215, false)]
    public void FindOnMap_ShouldOnlyHaveTheDigimonOnThePictureOrJustOutsideIt(int x, int z, bool isOnMap)
    {
        // Act
        List<(MapDigimon Digimon, double Left, double Top)> result = Find([Create("Agumon", x, z)]).Digimon;

        // Assert
        result.Count.ShouldBe(isOnMap ? 1 : 0);

        foreach ((MapDigimon _, double left, double top) in result)
        {
            left.ShouldBeInRange(ScreenRows.DIGIMON_ICON_SIZE / 2, MAP_WIDTH - ScreenRows.DIGIMON_ICON_SIZE / 2);
            top.ShouldBeInRange(ScreenRows.DIGIMON_ICON_SIZE / 2, MAP_HEIGHT - ScreenRows.DIGIMON_ICON_SIZE / 2);
        }
    }

    [Test]
    public void FindOnMap_ShouldOnlyMoveTheOnesApartThatAreNotThere_WhenTheyShareASpot()
    {
        // Arrange
        MapDigimon[] digimon = [Create("Agumon", 0, 0), Create("Betamon", 0, 0), Create("Gabumon", 50, 0, true), Create("Elecmon", 50, 0, true), Create("Elecmon", 50, 0, true)];

        // Act
        (List<(MapDigimon Digimon, double Left, double Top)> result, List<SharedSpot> spots) = Find(digimon);

        // Assert: who is there comes first, and the same one twice is shown once.
        result.Select(item => item.Digimon.Name).ShouldBe(["Agumon", "Betamon", "Gabumon", "Elecmon"]);
        result.Take(2).ShouldAllBe(item => item.Left == 400 && item.Top == 300);
        (result[2].Left, result[2].Top).ShouldNotBe((result[3].Left, result[3].Top));
        spots.ShouldHaveSingleItem().Position.ShouldBe(new MapPoint(500, 300));
    }

    [Test]
    public void MoveMarkers_ShouldKeepTheMarkers_UntilThereAreOtherDigimon()
    {
        // Arrange
        ScreenRows sut = CreateRows();
        MapDigimon agumon = Create("Agumon", 0, 0), betamon = Create("Betamon", 0, 0, true);

        // Act & Assert
        IReadOnlyList<DigimonMarker> first = sut.MoveMarkers([], [(agumon, 10, 20), (betamon, 30, 40)], ["Red", null]);
        first.Select(marker => (marker.Label.Text, marker.Left, marker.Top, marker.Label.Color, marker.IsGone, marker.StandsStill)).ShouldBe([("Agumon", 10, 20, "Red", false, false), ("Betamon", 30, 40, null, true, true)]);
        first[0].IconPath.ShouldNotBeNull().ShouldContain("agumon");

        _config.ShowResidentLabels = false;
        IReadOnlyList<DigimonMarker> moved = sut.MoveMarkers(first, [(agumon, 11, 21), (betamon, 31, 41)], [null, "Blue"]);
        _config.ShowResidentLabels = true;
        moved.ShouldBeSameAs(first);
        moved.Select(marker => (marker.Left, marker.Top, marker.Label.Color, marker.Label.IsShown)).ShouldBe([(11, 21, null, false), (31, 41, "Blue", false)]);

        // Betamon comes back.
        IReadOnlyList<DigimonMarker> other = sut.MoveMarkers(moved, [(agumon, 11, 21), (betamon with { IsGone = false }, 31, 41)], [null, null]);
        other.ShouldNotBeSameAs(moved);
        other[1].IsGone.ShouldBeFalse();
    }

    [Test]
    public void Player_ShouldStandInItsPlaceOnTheMap_AndNeverOutsideIt()
    {
        // Arrange
        MapPlayerViewModelComponent sut = new();

        // Act & Assert
        sut.Move(CreatePicture((100, 50)), MAP_WIDTH, MAP_HEIGHT, []);
        (sut.Left, sut.Top, sut.Opacity).ShouldBe((600, 200, 1));

        sut.Move(CreatePicture((900, 900)), MAP_WIDTH, MAP_HEIGHT, []);
        (sut.Left, sut.Top).ShouldBe((MAP_WIDTH, 0));

        sut.Move(CreatePicture((-900, -900)), MAP_WIDTH, MAP_HEIGHT, []);
        (sut.Left, sut.Top).ShouldBe((0, MAP_HEIGHT));
    }

    // The player is at 400, 300, and an icon counts as in front of another one within three quarters of its size.
    [TestCase(400, 300, false, 0.5)]
    [TestCase(400, 300, true, 1)]
    [TestCase(420, 320, false, 0.5)]
    [TestCase(380, 280, false, 0.5)]
    [TestCase(430, 300, false, 1)]
    [TestCase(370, 300, false, 1)]
    [TestCase(400, 330, false, 1)]
    [TestCase(400, 270, false, 1)]
    public void Player_ShouldBeHalfTransparent_OnlyInFrontOfADigimonThatIsThere(double left, double top, bool isGone, double expected)
    {
        // Arrange
        MapPlayerViewModelComponent sut = new();
        DigimonMarker far = new(new MapLabel("A", "A"), null) { Left = 100, Top = 100 };
        DigimonMarker near = new(new MapLabel("B", "B") { Opacity = isGone ? ScreenRows.NOT_HERE_OPACITY : 1 }, null) { Left = left, Top = top };

        // Act
        sut.Move(CreatePicture((0, 0)), MAP_WIDTH, MAP_HEIGHT, [far, near]);

        // Assert
        sut.Opacity.ShouldBe(expected);
    }

    [Test]
    public void Description_ShouldTellWhetherTheItemIsThere()
    {
        // Arrange
        MapMarker sut = new(new Item(38, "Meat"), "Meat, Steak", 0, 0, true);

        // Act & Assert
        sut.Description.ShouldBe("Meat, Steak lies here");
        (sut with { LiesHere = false }).Description.ShouldBe("Meat, Steak can appear here");
    }

    [Test]
    public void Icons_ShouldBeTheOnesOfTheGame_AlsoForTheNamesThatDiffer()
    {
        // Act & Assert
        ImagePath.ItemIcon(126, "Weird Slime").ShouldEndWith("/126-weird-slime.png");
        ImagePath.ItemIcon(126, "Gold Acorn").ShouldEndWith("/126.png");
        MapDigimonIcons.Find("H-Kabuterimon").ShouldNotBeNull().ShouldEndWith("/herculeskabuterimon-icon.png");
        MapDigimonIcons.Find("Kabuterimon").ShouldNotBeNull().ShouldEndWith("/kabuterimon-icon.png");
    }

    private (List<(MapDigimon Digimon, double Left, double Top)> Digimon, List<SharedSpot> Spots) Find(IEnumerable<MapDigimon> digimon) => CreateRows().FindOnMap(CreatePicture((0, 0)), digimon, MAP_WIDTH, MAP_HEIGHT);

    private ScreenRows CreateRows() => new([], [], [], [], new HashSet<string>(), _config);

    private static MapDigimon Create(string name, int x, int z, bool isGone = false) => new(name, x, z, new ChargeArea(x, z, 0), isGone);

    /// <summary>Seen from straight above, with one pixel for every step in the world.</summary>
    private static ScreenPicture CreatePicture((int X, int Z) player)
    {
        byte[] camera = new byte[32];
        BitConverter.GetBytes((short)4096).CopyTo(camera, 0);
        BitConverter.GetBytes((short)-4096).CopyTo(camera, 10);
        BitConverter.GetBytes(1000).CopyTo(camera, 28);

        return new ScreenPicture(1, 400, 300, [], camera, 1000, player, []);
    }
}