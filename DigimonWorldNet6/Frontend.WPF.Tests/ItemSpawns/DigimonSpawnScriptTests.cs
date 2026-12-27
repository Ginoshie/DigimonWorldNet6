using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class DigimonSpawnScriptTests
{
    private const byte SCREEN = 12;
    private const byte MUCHOMON = 93;
    private const byte MOJYAMON = 78;
    private const int RECRUITED_TRIGGER = 255;

    // The place of the first command, after the section list.
    private const byte START = 10;

    [Test]
    public void GetSpawns_ShouldGiveTheHours_WhenTheDigimonDependsOnTheTime()
    {
        // Act: one Digimon from 7:00 to 19:00, the other one the rest of the day.
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
        [
            0x25, 105, 0x19, 0, 0x0A, 0, 107, 7, 0x8D, 0, 107, 19, 0x18, 0, START + 28, 0, 0x19, 0, .. Load(MUCHOMON), .. Place(MUCHOMON), 0x16, 0, START + 32, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MOJYAMON, MUCHOMON], ignoreOrder: true);
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).Hours.ShouldBe(Enumerable.Range(7, 12));
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).Hours.ShouldBe([0, 1, 2, 3, 4, 5, 6, 19, 20, 21, 22, 23]);
    }

    [TestCase(true, 24)]
    [TestCase(false, 0)]
    public void GetSpawns_ShouldFollowTheStory_WhenTheDigimonNeedsATrigger(bool isTriggerSet, int expectedHours)
    {
        // Act
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
            [0x19, 0, 0x00, 0, RECRUITED_TRIGGER, 0, 0x18, 0, START + 16, 0, 0x19, 0, .. Place(MUCHOMON)],
            isTriggerSet: trigger => trigger == RECRUITED_TRIGGER && isTriggerSet);

        // Assert
        spawns.Sum(spawn => spawn.Hours.Count).ShouldBe(expectedHours);
    }

    [Test]
    public void GetSpawns_ShouldGiveEveryDigimon_WhenTheGameRollsWhichOneAppears()
    {
        // Act
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
        [
            0x24, 0, 110, 1,
            0x19, 0, 0x08, 0, 110, 0, 0x18, 0, START + 20, 0, 0x19, 0, .. Place(MUCHOMON),
            0x19, 0, 0x08, 0, 110, 1, 0x18, 0, START + 36, 0, 0x19, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MOJYAMON, MUCHOMON], ignoreOrder: true);
        spawns.ShouldAllBe(spawn => spawn.Hours.Count == 24 && spawn.Chance == 0.5);
    }

    // Like Piximon, who gives way when the roll is too high. The second roll decides about the other one.
    [Test]
    public void GetSpawns_ShouldGiveTheChance_WhenTheGameRollsMoreThanOnce()
    {
        // Act
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
        [
            0x24, 0, 100, 99,
            0x19, 0, 0x0B, 0, 100, 2, 0x18, 0, START + 22, 0, 0x19, 0, .. Place(MUCHOMON), 0xFE, 0,
            0x24, 0, 100, 1,
            0x19, 0, 0x08, 0, 100, 0, 0x18, 0, START + 46, 0, 0x19, 0, .. Place(MOJYAMON), .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).Chance.ShouldBe(0.03, 0.0001);
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).Chance.ShouldBe(0.485, 0.0001);
    }

    [TestCase(1, true)]
    [TestCase(2, false)]
    public void GetSpawns_ShouldUseTheCounterOfTheScript_WhenItOnlyPlacesAFewDigimon(byte maximum, bool isPlaced)
    {
        // Act: the counter is 1 when it is compared, whatever the game has stored.
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
            [0x1E, 0, 38, 0, 0x1F, 0, 38, 1, 0x19, 0, 0x08, 0, 38, maximum, 0x18, 0, START + 24, 0, 0x19, 0, .. Place(MUCHOMON)],
            variable: _ => 5);

        // Assert
        spawns.Any().ShouldBe(isPlaced);
    }

    [Test]
    public void GetSpawns_ShouldFollowTheLoop_WhenTheScriptGoesBack()
    {
        // Act: the first time it places Muchomon and goes back, the second time it goes on to Mojyamon.
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read(
        [
            0x1F, 0, 39, 1, 0x19, 0, 0x0A, 0, 39, 2, 0x10, 0, START + 24, 0, 0x19, 0, .. Place(MUCHOMON), 0x16, 0, START, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MUCHOMON, MOJYAMON]);
        spawns.ShouldAllBe(spawn => spawn.Chance == 1);
    }

    [Test]
    public void GetSpawns_ShouldStop_WhenTheScriptGoesAroundForever()
    {
        // Act & Assert
        Read([.. Place(MUCHOMON), 0x16, 0, START, 0]).ShouldHaveSingleItem().Digimon.ShouldBe(MUCHOMON);
    }

    [Test]
    public void GetSpawns_ShouldTellWhoIsAnEnemy_WhenTheScreenAlsoHasAFriendlyDigimon()
    {
        // Act
        List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> spawns = Read([.. Place(MUCHOMON), .. Place(MOJYAMON, isEnemy: 0)]);

        // Assert
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).IsEnemy.ShouldBeTrue();
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).IsEnemy.ShouldBeFalse();
    }

    [Test]
    public void GetSpawns_ShouldBeEmpty_WhenTheScriptHasNoSuchScreen()
    {
        // Act & Assert
        Create([.. Place(MUCHOMON)]).GetSpawns(SCREEN + 1).ShouldBeEmpty();
        new DigimonSpawnScript(new GameScript([]), _ => false, _ => 0).GetSpawns(SCREEN).ShouldBeEmpty();
        new DigimonSpawnScript(new GameScript(new byte[0x4000]), _ => false, _ => 0).GetSpawns(0).ShouldBeEmpty();
    }

    private static List<(byte Digimon, List<int> Hours, double Chance, bool IsEnemy)> Read(byte[] commands, Func<int, bool>? isTriggerSet = null, Func<byte, byte>? variable = null) =>
        Create(commands, isTriggerSet, variable).GetSpawns(SCREEN);

    private static DigimonSpawnScript Create(byte[] commands, Func<int, bool>? isTriggerSet = null, Func<byte, byte>? variable = null) =>
        new(new GameScript([0, 0, SCREEN, 0, START, 0, 0xFF, 0xFF, 0xFF, 0xFF, .. commands, 0xFE, 0]), isTriggerSet ?? (_ => false), variable ?? (_ => 0));

    private static byte[] Load(byte digimon) => [0x46, digimon];

    private static byte[] Place(byte digimon, byte isEnemy = 1) => [0x47, digimon, 0, isEnemy];
}