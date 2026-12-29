using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class PossibleItemsTests
{
    private const byte ROLL = 110;
    private const byte MUSHROOM = 69;
    private const byte STEAK = 40;

    // The place of the first command, after the section list.
    private const byte START = 10;

    [Test]
    public void GetItems_ShouldGiveTheChance_WhenAnItemNeedsALowRoll()
    {
        // Act: the first mushroom of the first screen of Native Forest.
        List<(byte Item, double Chance)> spawns = Read([.. Random(99), .. IfRollAtMost(2, START + 22), .. Spawn(MUSHROOM)]);

        // Assert
        ShouldBe(spawns, (MUSHROOM, 0.03));
    }

    [Test]
    public void GetItems_ShouldGiveEveryItemTheSameChance_WhenOneRollPlacesSeveral()
    {
        // Act
        List<(byte Item, double Chance)> spawns = Read([.. Random(99), .. IfRollAtMost(9, START + 28), .. Spawn(MUSHROOM), .. Spawn(MUSHROOM, 62)]);

        // Assert
        ShouldBe(spawns, (MUSHROOM, 0.1), (MUSHROOM, 0.1));
    }

    [Test]
    public void GetItems_ShouldRollAgainForTheNextItem_WhenTheFirstIsSkipped()
    {
        // Act
        List<(byte Item, double Chance)> spawns = Read(
        [
            .. Random(99), .. IfRollAtMost(29, START + 22), .. Spawn(MUSHROOM),
            .. Random(99), .. IfRollAtMost(39, START + 44), .. Spawn(STEAK)
        ]);

        // Assert
        ShouldBe(spawns, (MUSHROOM, 0.3), (STEAK, 0.4));
    }

    [Test]
    public void GetItems_ShouldKeepTheRoll_WhenItIsComparedTwice()
    {
        // Act: the second item only needs a roll the first one also has.
        List<(byte Item, double Chance)> spawns = Read(
        [
            .. Random(99), .. IfRollAtMost(29, START + 40), .. Spawn(MUSHROOM), .. IfRollAtMost(9, START + 40), .. Spawn(STEAK)
        ]);

        // Assert
        ShouldBe(spawns, (MUSHROOM, 0.3), (STEAK, 0.1));
    }

    [Test]
    public void GetItems_ShouldGiveAlways_WhenThereIsNoRollOrEveryRollIsGood()
    {
        // Act
        List<(byte Item, double Chance)> spawns = Read([.. Spawn(STEAK), .. Random(3), .. IfRollAtMost(16, START + 28), .. Spawn(MUSHROOM)]);

        // Assert
        ShouldBe(spawns, (STEAK, 1), (MUSHROOM, 1));
    }

    [Test]
    public void GetItems_ShouldGiveTheTile_WhenAnItemIsPlaced()
    {
        // Act
        List<(byte Item, double Chance, short TileX, short TileY)> spawns = new PossibleSpawns(new GameScript(CreateScript(Spawn(STEAK)))).GetItems();

        // Assert
        spawns.ShouldBe([(STEAK, 1, 61, 64)]);
    }

    [Test]
    public void GetItemChance_ShouldCountTheItemOnce_WhenItCanAppearOnMoreSpots()
    {
        // Arrange: two steaks on one roll of 10%, then one on another roll of 50%.
        PossibleSpawns sut = new(new GameScript(CreateScript(
        [
            .. Random(99), .. IfRollAtMost(9, START + 28), .. Spawn(STEAK), .. Spawn(STEAK, 62),
            .. Random(99), .. IfRollAtMost(49, START + 50), .. Spawn(STEAK, 63)
        ])));

        // Act & Assert
        sut.GetItemChance(STEAK).ShouldBe(0.55, 0.0001);
        sut.GetItemChance(MUSHROOM).ShouldBe(0);
    }

    [Test]
    public void GetItems_ShouldBeEmpty_WhenNoScriptIsLoaded()
    {
        // Act & Assert
        new PossibleSpawns(new GameScript(new byte[0x4000])).GetItems().ShouldBeEmpty();
        new PossibleSpawns(new GameScript([])).GetItems().ShouldBeEmpty();
    }

    private static List<(byte Item, double Chance)> Read(byte[] commands) =>
        new PossibleSpawns(new GameScript(CreateScript(commands))).GetItems().Select(spawn => (spawn.Item, spawn.Chance)).ToList();

    private static byte[] CreateScript(byte[] commands) => [0, 0, 0xFE, 0, START, 0, 0xFF, 0xFF, 0xFF, 0xFF, .. commands, 0xFE, 0];

    private static void ShouldBe(List<(byte Item, double Chance)> spawns, params (byte Item, double Chance)[] expected)
    {
        spawns.Select(spawn => spawn.Item).ShouldBe(expected.Select(spawn => spawn.Item));
        spawns.Select(spawn => spawn.Chance).ShouldBe(expected.Select(spawn => spawn.Chance), 0.0001);
    }

    private static byte[] Random(byte maximum) => [0x24, 0, ROLL, maximum];

    private static byte[] IfRollAtMost(byte maximum, byte otherwise) => [0x19, 0, 0x0B, 0, ROLL, maximum, 0x18, 0, otherwise, 0, 0x19, 0];

    private static byte[] Spawn(byte item, byte tileX = 61) => [0x74, item, tileX, 0, 64, 0];
}