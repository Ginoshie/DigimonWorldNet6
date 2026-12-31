using DigimonWorld.Frontend.Common.DigiRadar;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Configuration;
using Shouldly;

namespace Frontend.Common.Tests.DigiRadar;

[TestFixture]
public sealed class ScreenRowsTests
{
    private static readonly int[] _allDay = Enumerable.Range(0, 24).ToArray();
    private static readonly int[] _night = [19, 20, 21];

    private readonly DigiRadarConfig _config = new();

    [Test]
    public void IsEmpty_ShouldOnlyCountRecruitsResidentsAndEnemies()
    {
        // Arrange
        DigimonSpawn friendly = new("Tanemon", _allDay, 1, false);

        // Act & Assert
        Create().IsEmpty.ShouldBeTrue();
        Create(spawns: [friendly]).IsEmpty.ShouldBeTrue();
        Create(spawns: [friendly with { IsEnemy = true }]).IsEmpty.ShouldBeFalse();
        Create(recruits: [new Recruit("Agumon", null, false)]).IsEmpty.ShouldBeFalse();
        Create(residents: [friendly]).IsEmpty.ShouldBeFalse();
    }

    [Test]
    public void CreateEnemies_ShouldBeInOrderOfTheirNames_WithoutRecruitsAndFriendlyDigimon()
    {
        // Arrange
        ScreenRows sut = Create(
            spawns: [new("Weedmon", _allDay, 1, true), new("Agumon", _allDay, 1, true), new("Tanemon", _allDay, 1, false), new("Goburimon", _night, 1, true)],
            recruits: [new Recruit("Agumon", null, false)],
            here: ["Weedmon"]);

        // Act
        List<DigimonRow> result = sut.CreateEnemies();

        // Assert
        result.Select(row => (row.Name, row.Details, row.IsHere)).ShouldBe([("Goburimon", "19:00 - 22:00", false), ("Weedmon", "All day", true)]);

        _config.ShowEnemies = false;
        sut.CreateEnemies().ShouldBeEmpty();
        _config.ShowEnemies = true;
    }

    [Test]
    public void CreateResidents_ShouldBeInOrderOfTheirNames_WithoutRecruitsAndMoves()
    {
        // Arrange
        ScreenRows sut = Create(
            residents: [new("Tokomon", _allDay, 1, false), new("Agumon", _allDay, 1, false), new("Jijimon", _night, 0.25, false)],
            recruits: [new Recruit("Agumon", null, false)],
            moves: [new EnemyMove("Tokomon", "Spit Fire", MoveStatus.Unknown, 0)]);

        // Act
        List<DigimonRow> result = sut.CreateResidents();

        // Assert
        result.Select(row => (row.Name, row.Details, row.Moves.Count)).ShouldBe([("Jijimon", "25%, 19:00 - 22:00", 0), ("Tokomon", "All day", 0)]);

        _config.ShowResidents = false;
        sut.CreateResidents().ShouldBeEmpty();
        _config.ShowResidents = true;
    }

    [TestCase(true, true, "All day", "50% chance")]
    [TestCase(true, false, "All day", "Not always here")]
    [TestCase(false, true, "19:00 - 22:00", "50%, 19:00 - 22:00")]
    [TestCase(false, false, "19:00 - 22:00", "19:00 - 22:00")]
    public void Details_ShouldGiveTheChance_OnlyWhenItIsNotAlwaysThere(bool isAllDay, bool showsPercentages, string always, string sometimes)
    {
        // Arrange
        _config.ShowPercentages = showsPercentages;
        int[] hours = isAllDay ? _allDay : _night;

        // Act
        List<DigimonRow> result = Create(spawns: [new("A", hours, 1, true), new("B", hours, 0.5, true)]).CreateEnemies();

        // Assert
        result.Select(row => row.Details).ShouldBe([always, sometimes]);
        _config.ShowPercentages = true;
    }

    [TestCase(true, true, 1, "Recruited")]
    [TestCase(true, true, 0.5, "Recruited, 50% chance")]
    [TestCase(false, false, 0.5, "Not available now")]
    [TestCase(false, true, 1, "Not recruited")]
    [TestCase(false, true, 0.5, "50% chance")]
    [TestCase(null, true, 1, "Can be recruited")]
    [TestCase(null, true, 0.5, "50% chance")]
    public void CreateRecruits_ShouldTellTheProgress_ForEveryRecruit(bool? isRecruited, bool isAvailable, double chance, string expected)
    {
        // Act
        ScreenRows sut = Create(spawns: [new("Other", _night, 0.1, true), new("Agumon", _allDay, chance, false)], recruits: [new Recruit("Agumon", isRecruited, false, isAvailable)]);

        // Assert
        DigimonRow row = sut.CreateRecruits().ShouldHaveSingleItem();
        (row.Name, row.Details).ShouldBe(("* Agumon *", expected));
    }

    [Test]
    public void CreateRecruits_ShouldTellTheHours_WhenItIsNotThereAllDay()
    {
        // Act & Assert
        Create(spawns: [new("Agumon", _night, 1, false)], recruits: [new Recruit("Agumon", null, false)]).CreateRecruits()[0].Details.ShouldBe("19:00 - 22:00");
    }

    [TestCase(false, false, 0)]
    [TestCase(true, false, 2)]
    [TestCase(false, true, 2)]
    public void CreateRecruits_ShouldOnlyGiveMoves_WhenItCanBeFought(bool fights, bool isEnemy, int expected)
    {
        // Arrange
        EnemyMove[] moves = [new("Agumon", "Spit Fire", MoveStatus.CannotLearn, 0), new("Agumon", "Megaton Punch", MoveStatus.Unknown, 0), new("Other", "Horizontal Kick", MoveStatus.Unknown, 0)];

        // Act
        ScreenRows sut = Create(spawns: [new("Agumon", _allDay, 1, isEnemy)], recruits: [new Recruit("Agumon", null, fights)], moves: moves);

        // Assert
        sut.CreateRecruits()[0].Moves.Count.ShouldBe(expected);
    }

    [Test]
    public void Moves_ShouldFollowTheSettings()
    {
        // Arrange
        ScreenRows sut = Create(spawns: [new("A", _allDay, 1, true)], moves: [new("A", "Hard", MoveStatus.CannotLearn, 0), new("A", "Easy", MoveStatus.Unknown, 0)]);

        // Act & Assert
        _config.ShowUnlearnableMoves = false;
        sut.CreateEnemies()[0].Moves.Select(move => move.Name).ShouldBe(["Easy"]);

        _config.ShowUnlearnableMoves = true;
        _config.ShowLearnableMoves = false;
        sut.CreateEnemies()[0].Moves.Select(move => move.Name).ShouldBe(["Hard"]);
        _config.ShowLearnableMoves = true;
    }

    [Test]
    public void ShownOnMap_ShouldFollowTheSettingOfItsKind()
    {
        // Arrange
        ScreenRows sut = Create(spawns: [new("Enemy", _allDay, 1, true), new("Friend", _allDay, 1, false)], recruits: [new Recruit("Recruit", null, false)]);
        DigiRadarConfig hidden = new() { ShowEnemies = false, ShowRecruits = false, ShowResidents = false, ShowEnemyLabels = false, ShowRecruitLabels = false, ShowResidentLabels = false };
        ScreenRows hiding = new([new("Enemy", _allDay, 1, true)], [new Recruit("Recruit", null, false)], [], [], new HashSet<string>(), hidden);

        foreach (string name in new[] { "Enemy", "Friend", "Recruit" })
        {
            // Act & Assert
            sut.IsShownOnMap(name).ShouldBeTrue();
            hiding.IsShownOnMap(name).ShouldBeFalse();
            sut.CreateLabel(name, false).IsShown.ShouldBeTrue();
            hiding.CreateLabel(name, false).IsShown.ShouldBeFalse();
        }

        hidden.ShowEnemies = hidden.ShowEnemyLabels = true;
        hiding.IsShownOnMap("Enemy").ShouldBeTrue();
        hiding.IsShownOnMap("Recruit").ShouldBeFalse();
        hiding.CreateLabel("Enemy", false).IsShown.ShouldBeTrue();
        hiding.CreateLabel("Friend", false).IsShown.ShouldBeFalse();
        hidden.ShowRecruits = hidden.ShowRecruitLabels = true;
        hiding.IsShownOnMap("Recruit").ShouldBeTrue();
        hiding.IsShownOnMap("Friend").ShouldBeFalse();
        hiding.CreateLabel("Recruit", false).IsShown.ShouldBeTrue();
        hiding.CreateLabel("Friend", false).IsShown.ShouldBeFalse();
    }

    [TestCase(false, 1, false, "A")]
    [TestCase(false, 0.5, false, "A (50%)")]
    [TestCase(true, 1, false, "A (follows you)")]
    [TestCase(true, 0.5, false, "A (50%) (follows you)")]
    [TestCase(true, 1, true, "A")]
    public void CreateLabel_ShouldTellTheChanceAndWhetherItFollows(bool followsPlayer, double chance, bool isGone, string expected)
    {
        // Act
        MapLabel label = Create().CreateLabel("A", followsPlayer, chance, isGone);

        // Assert
        (label.Key, label.Text, label.IconSize).ShouldBe(("A", expected, ScreenRows.DIGIMON_ICON_SIZE));
        label.Opacity.ShouldBe(isGone ? 0.5 : 1);
    }

    [Test]
    public void CreateRecruits_ShouldBeInOrderOfTheirNames()
    {
        // Act & Assert
        Create(recruits: [new Recruit("Penguinmon", null, false), new Recruit("Agumon", null, false)]).CreateRecruits().Select(row => row.Name).ShouldBe(["* Agumon *", "* Penguinmon *"]);
    }

    [Test]
    public void CreateItems_ShouldBeInOrderOfTheirNames_AndGiveTheirChance()
    {
        // Arrange
        Item steak = new(40, "Steak"), meat = new(38, "Meat"), disk = new(1, "Disk");
        ItemSpot[] here = [CreateSpot(meat), CreateSpot(disk), CreateSpot(meat)];
        PossibleItem[] possible = [new(steak, 0.004), new(meat, 0.75)];

        // Act & Assert
        ScreenRows.CreateItems(here, possible, _config).ShouldBe([new ItemRow(disk, "1x Disk", "", true), new ItemRow(meat, "2x Meat", "75%", true), new ItemRow(steak, "Steak", "<1%", false)]);
        ScreenRows.CreateItems([], possible, new DigiRadarConfig { ShowPercentages = false }).ShouldBe([new ItemRow(meat, "Meat", "", false), new ItemRow(steak, "Steak", "", false)]);
    }

    [TestCase(-5, 100, 17)]
    [TestCase(50, 100, 50)]
    [TestCase(99, 100, 83)]
    [TestCase(10, 20, 17)]
    public void KeepOnMap_ShouldKeepTheWholeIconOnTheMap(double middle, double mapSize, double expected)
    {
        // Act & Assert
        ScreenRows.KeepOnMap(middle, 34, mapSize).ShouldBe(expected);
    }

    [TestCase(1, "100%")]
    [TestCase(0.01, "1%")]
    [TestCase(0.0099, "<1%")]
    [TestCase(0.126, "13%")]
    public void ToPercentage_ShouldRound(double chance, string expected)
    {
        // Act & Assert
        ScreenRows.ToPercentage(chance).ShouldBe(expected);
    }

    [Test]
    public void KeepIfSame_ShouldOnlyGiveTheNewList_WhenItIsDifferent()
    {
        // Arrange
        IReadOnlyList<int> current = [1, 2], same = [1, 2], other = [2, 1];

        // Act & Assert
        ScreenRows.KeepIfSame(current, same).ShouldBeSameAs(current);
        ScreenRows.KeepIfSame(current, other).ShouldBeSameAs(other);
    }

    private ScreenRows Create(DigimonSpawn[]? spawns = null, Recruit[]? recruits = null, DigimonSpawn[]? residents = null, EnemyMove[]? moves = null, string[]? here = null) =>
        new(spawns ?? [], recruits ?? [], residents ?? [], moves ?? [], (here ?? []).ToHashSet(), _config);

    private static ItemSpot CreateSpot(Item item) => new(item, 0, 0);

    [TestCase(50, 50)]
    [TestCase(-60, 10)]
    [TestCase(5, 10)]
    [TestCase(95, 90)]
    [TestCase(160, 90)]
    public void KeepOnMap_ShouldMoveAnIconOverTheEdge_SoItIsCompletelyOnTheMap(double middle, double expected)
    {
        // Act & Assert
        ScreenRows.KeepOnMap(middle, 20, 100).ShouldBe(expected);
        ScreenRows.KeepOnMap(middle, 20, 0).ShouldBe(10);
    }

    [Test]
    public void Labels_ShouldMarkRecruits_AndOnlyFollowTheSettingOfTheirKind()
    {
        // Arrange
        ScreenRows sut = Create(spawns: [new("Weedmon", _allDay, 1, true), new("Agumon", _allDay, 1, false)], recruits: [new Recruit("Agumon", null, false), new Recruit("Betamon", null, false)], residents: [new("Tokomon", _allDay, 1, false)]);

        // Act & Assert
        new[] { "Weedmon", "Agumon", "Tokomon" }.Select(name => sut.CreateLabel(name, false).Text).ShouldBe(["Weedmon", "* Agumon *", "Tokomon"]);
        sut.IsEmpty.ShouldBeFalse();
        _config.ShowEnemyLabels = _config.ShowEnemies = false;
        new[] { "Weedmon", "Agumon", "Tokomon" }.Select(name => sut.CreateLabel(name, false).IsShown).ShouldBe([false, true, true]);
        new[] { "Weedmon", "Agumon", "Tokomon" }.Select(sut.IsShownOnMap).ShouldBe([false, true, true]);
        _config.ShowEnemyLabels = _config.ShowEnemies = true;

        // Betamon has no place in the script.
        sut.CreateRecruits().Select(row => row.Details).ShouldBe(["Can be recruited", "Can be recruited"]);
        Create(recruits: [new Recruit("Agumon", null, false)], residents: [new("Tokomon", _allDay, 1, false)]).IsEmpty.ShouldBeFalse();
    }
}