using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class PossibleDigimonTests
{
    private const byte SCREEN = 12;
    private const byte MUCHOMON = 93;
    private const byte MOJYAMON = 78;

    // The place of the first command, after the section list.
    private const byte START = 10;

    [Test]
    public void GetDigimon_ShouldGiveTheHours_WhenTheDigimonDependsOnTheTime()
    {
        // Act: one Digimon from 7:00 to 19:00, the other one the rest of the day.
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read(
        [
            0x25, 105, 0x19, 0, 0x0A, 0, 107, 7, 0x8D, 0, 107, 19, 0x18, 0, START + 28, 0, 0x19, 0, .. Load(MUCHOMON), .. Place(MUCHOMON), 0x16, 0, START + 32, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MOJYAMON, MUCHOMON], ignoreOrder: true);
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).Chances.Index().Where(hour => hour.Item > 0).Select(hour => hour.Index).ShouldBe(Enumerable.Range(7, 12));
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).Chances.Index().Where(hour => hour.Item > 0).Select(hour => hour.Index).ShouldBe([0, 1, 2, 3, 4, 5, 6, 19, 20, 21, 22, 23]);
    }

    [Test]
    public void GetDigimon_ShouldGiveEveryDigimon_WhenTheGameRollsWhichOneAppears()
    {
        // Act
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read(
        [
            0x24, 0, 110, 1,
            0x19, 0, 0x08, 0, 110, 0, 0x18, 0, START + 20, 0, 0x19, 0, .. Place(MUCHOMON),
            0x19, 0, 0x08, 0, 110, 1, 0x18, 0, START + 36, 0, 0x19, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MOJYAMON, MUCHOMON], ignoreOrder: true);
        spawns.ShouldAllBe(spawn => spawn.Chances.Count == 24 && spawn.Chances.All(chance => chance == 0.5));
    }

    // Like Piximon, who gives way when the roll is too high. The second roll decides about the other one.
    [Test]
    public void GetDigimon_ShouldGiveTheChance_WhenTheGameRollsMoreThanOnce()
    {
        // Act
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read(
        [
            0x24, 0, 100, 99,
            0x19, 0, 0x0B, 0, 100, 2, 0x18, 0, START + 22, 0, 0x19, 0, .. Place(MUCHOMON), 0xFE, 0,
            0x24, 0, 100, 1,
            0x19, 0, 0x08, 0, 100, 0, 0x18, 0, START + 46, 0, 0x19, 0, .. Place(MOJYAMON), .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).Chances[0].ShouldBe(0.03, 0.0001);
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).Chances[0].ShouldBe(0.485, 0.0001);
    }

    [TestCase(1, true)]
    [TestCase(2, false)]
    public void GetDigimon_ShouldUseTheCounterOfTheScript_WhenItOnlyPlacesAFewDigimon(byte maximum, bool isPlaced)
    {
        // Act: the counter is 1 when it is compared.
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read(
            [0x1E, 0, 38, 0, 0x1F, 0, 38, 1, 0x19, 0, 0x08, 0, 38, maximum, 0x18, 0, START + 24, 0, 0x19, 0, .. Place(MUCHOMON)]);

        // Assert
        spawns.Any().ShouldBe(isPlaced);
    }

    [Test]
    public void GetDigimon_ShouldFollowTheLoop_WhenTheScriptGoesBack()
    {
        // Act: the first time it places Muchomon and goes back, the second time it goes on to Mojyamon.
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read(
        [
            0x1F, 0, 39, 1, 0x19, 0, 0x0A, 0, 39, 2, 0x10, 0, START + 24, 0, 0x19, 0, .. Place(MUCHOMON), 0x16, 0, START, 0, .. Place(MOJYAMON)
        ]);

        // Assert
        spawns.Select(spawn => spawn.Digimon).ShouldBe([MUCHOMON, MOJYAMON]);
        spawns.ShouldAllBe(spawn => spawn.Chances.All(chance => chance == 1));
    }

    [Test]
    public void GetDigimon_ShouldStop_WhenTheScriptGoesAroundForever()
    {
        // Act & Assert
        Read([.. Place(MUCHOMON), 0x16, 0, START, 0]).ShouldHaveSingleItem().Digimon.ShouldBe(MUCHOMON);
    }

    [Test]
    public void GetDigimon_ShouldTellWhoIsAnEnemy_WhenTheScreenAlsoHasAFriendlyDigimon()
    {
        // Act
        List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> spawns = Read([.. Place(MUCHOMON), .. Place(MOJYAMON, isEnemy: 0)]);

        // Assert
        spawns.Single(spawn => spawn.Digimon == MUCHOMON).IsEnemy.ShouldBeTrue();
        spawns.Single(spawn => spawn.Digimon == MOJYAMON).IsEnemy.ShouldBeFalse();
    }

    [Test]
    public void GetDigimon_ShouldBeEmpty_WhenTheScriptHasNoSuchScreen()
    {
        // Act & Assert
        Create([.. Place(MUCHOMON)]).GetDigimon(SCREEN + 1).ShouldBeEmpty();
        new PossibleSpawns(new GameScript([])).GetDigimon(SCREEN).ShouldBeEmpty();
        new PossibleSpawns(new GameScript(new byte[0x4000])).GetDigimon(0).ShouldBeEmpty();
    }

    private static List<(byte Digimon, IReadOnlyList<double> Chances, bool IsEnemy)> Read(byte[] commands) => Create(commands).GetDigimon(SCREEN);

    private static PossibleSpawns Create(byte[] commands) => new(new GameScript([0, 0, SCREEN, 0, START, 0, 0xFF, 0xFF, 0xFF, 0xFF, .. commands, 0xFE, 0]));

    private static byte[] Load(byte digimon) => [0x46, digimon];

    private static byte[] Place(byte digimon, byte isEnemy = 1) => [0x47, digimon, 0, isEnemy];
}