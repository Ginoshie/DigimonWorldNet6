using Shared.Services.Events;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ScreenDigimonTests
{
    private static readonly List<int> _allDay = Enumerable.Range(0, 24).ToList();

    [Test]
    public void Hour_ShouldBeWhenThePlayerEnteredTheScreen_WhileTheTimeGoesOn()
    {
        // Arrange
        FakeRam ram = new();
        ram.WriteByte(0x134DA8, 1);
        ram.WriteByte(0x1BE031 + 107, 7);
        using ScreenDigimon sut = new(ram, FakeRam.Psx);
        sut.UpdateData();
        sut.UpdateData();
        ram.WriteByte(0x1BE031 + 107, 8);

        // Act & Assert
        sut.UpdateData();
        sut.Hour.ShouldBe(7);

        // Act & Assert: a battle uses the same memory.
        ram.WriteByte(0x134DA8, 2);
        ram.WriteByte(0x134F0A, 1);
        sut.UpdateData();
        sut.Hour.ShouldBe(7);

        // Act & Assert
        ram.WriteByte(0x134F0A, 0);
        sut.UpdateData();
        sut.Hour.ShouldBe(8);
    }

    // The second screen is outside the city.
    [TestCase(168, new[] { "Kunemon" })]
    [TestCase(112, new[] { "Kunemon" })]
    [TestCase(218, new[] { "Kunemon" })]
    [TestCase(167, new string[0])]
    [TestCase(219, new string[0])]
    public void GetResidents_ShouldOnlyGiveTheFriendlyDigimon_WhenTheScreenIsInTheCity(byte screen, string[] expected)
    {
        // Arrange
        DigimonSpawn[] spawns = [new("Kunemon", _allDay, 1, false), new("Dokunemon", _allDay, 1, true)];

        // Act & Assert
        ScreenDigimon.GetResidents(spawns, screen).Select(resident => resident.Name).ShouldBe(expected);
    }

    [Test]
    public void CreateSpawns_ShouldGiveEveryNameOnce_WhenTheGameHasMoreIds()
    {
        // Arrange: the game has two IDs for Kunemon, and the wrong name for the wild MetalMamemon.
        FakeRam ram = new();
        WriteName(ram, 32, "Kunemon\0"u8);
        WriteName(ram, 152, "Kunemon\0"u8);
        WriteName(ram, 27, "MetalMamemon\0"u8);
        WriteName(ram, 149, "MetalGreymon\0"u8);

        // Act
        List<DigimonSpawn> spawns = ScreenDigimon.CreateSpawns(ram, FakeRam.Psx, [(32, [7, 8], 0.25, false), (152, [6, 7], 0.5, true), (149, _allDay, 1, true)]);

        // Assert
        spawns.Select(spawn => spawn.Name).ShouldBe(["Kunemon", "MetalMamemon"]);
        spawns[0].Hours.ShouldBe([6, 7, 8]);
        (spawns[0].Chance, spawns[0].IsEnemy).ShouldBe((0.75, true));
    }

    private static void WriteName(FakeRam ram, int digimon, ReadOnlySpan<byte> name)
    {
        for (int index = 0; index < name.Length; index++)
        {
            ram.WriteByte(0x12CEB4 + digimon * 52 + index, name[index]);
        }
    }

    [Test]
    public void CreateSpawns_ShouldLeaveOutADigimonThatTheGameDoesNotHave()
    {
        // Arrange
        FakeRam ram = new();
        WriteName(ram, DigimonNames.COUNT - 1, "Last\0"u8);
        WriteName(ram, DigimonNames.COUNT, "Other\0"u8);

        // Act & Assert
        ScreenDigimon.CreateSpawns(ram, FakeRam.Psx, [((byte)(DigimonNames.COUNT - 1), _allDay, 1, false), ((byte)DigimonNames.COUNT, _allDay, 1, false)]).ShouldHaveSingleItem().Name.ShouldBe("Last");
    }

    // The play time counts 20 frames per second. It goes back, or further ahead than the game can play between two checks.
    [TestCase(9999, 1)]
    [TestCase(10600, 0)]
    [TestCase(10601, 1)]
    public void Hour_ShouldBeReadAgain_WhenTheUserLoadsAStateOnTheSameScreen(int playtime, int expectedSignals)
    {
        // Arrange
        const int PLAYTIME = 0x134F00;
        FakeRam ram = new();
        ram.WriteByte(0x134DA8, 1);
        ram.WriteByte(0x1BE031 + 107, 7);
        ram.WriteInt32(PLAYTIME, 10000);
        using ScreenDigimon sut = new(ram, FakeRam.Psx);
        sut.UpdateData();
        sut.UpdateData();
        int signals = 0;
        using IDisposable subscription = EmulatorLinkEventHub.ScreenDigimonSynchronizedObservable.Subscribe(_ => signals++);
        ram.WriteByte(0x1BE031 + 107, 20);

        // Act
        ram.WriteInt32(PLAYTIME, playtime);
        sut.UpdateData();

        // Assert
        signals.ShouldBe(expectedSignals);
        sut.Hour.ShouldBe(expectedSignals == 1 ? 20 : 7);
    }
}