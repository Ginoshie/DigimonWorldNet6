using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ScreenDigimonTests
{
    private const byte SCREEN = 1;
    private const int KUNEMON_TRIGGER_BYTE = 0x1BDFCD + 232 / 8;

    private FakeRam _ram = null!;
    private ScreenDigimon _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();
        _ram.WriteByte(0x134DA8, SCREEN);
        // The game has two IDs for Kunemon.
        Write(0x12CEB4 + 32 * 52, "Kunemon\0"u8);
        Write(0x12CEB4 + 152 * 52, "Kunemon\0"u8);
        Write(0x12CEB4 + 74 * 52, "Dokunemon\0"u8);
        Write(0x1B1D30, [0, 0, SCREEN, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x47, 152, 0, 0, 0x47, 74, 1, 1, 0xFE, 0]);
        Write(0x1B9ED8, [0, 0, 6, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x1C, 0, 232, 0, 0xFE, 0]);

        _sut = new ScreenDigimon(_ram, FakeRam.Psx);
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void UpdateData_ShouldGiveTheDigimonAndTheRecruits_WhenThePlayerIsOnAScreen()
    {
        // Act
        _sut.UpdateData();

        // Assert
        _sut.Spawns.Select(spawn => spawn.Name).ShouldBe(["Kunemon", "Dokunemon"]);
        _sut.Spawns[0].Hours.ShouldBe(Enumerable.Range(0, 24));
        _sut.Recruits.ShouldBe([new Recruit("Kunemon", false, false)]);
    }

    // The second screen is outside the city.
    [TestCase(168, new[] { "Kunemon" })]
    [TestCase(112, new[] { "Kunemon" })]
    [TestCase(219, new string[0])]
    public void Residents_ShouldOnlyBeTheFriendlyDigimon_WhenThePlayerIsInTheCity(byte screen, string[] expected)
    {
        // Arrange
        _ram.WriteByte(0x134DA8, screen);
        _ram.WriteByte(0x1B1D32, screen);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Spawns.Count.ShouldBe(2);
        _sut.Residents.Select(resident => resident.Name).ShouldBe(expected);
    }

    [Test]
    public void Residents_ShouldShowWhoIsNotRecruited_WhenTheyCanLiveHere()
    {
        // Arrange: Koromon is always there, Kabuterimon only when it is recruited.
        Write(0x12CEB4 + 2 * 52, "Koromon\0"u8);
        Write(0x12CEB4 + 19 * 52, "Kabuterimon\0"u8);
        Write(0x12CEB4 + 141 * 52, "Kabuterimon\0"u8);
        Write(0x1B1D30, [0, 0, 112, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x47, 2, 0, 0, 0x19, 0, 0, 0, 219, 0, 0x18, 0, 30, 0, 0x19, 0, 0x47, 141, 1, 0, 0xFE, 0]);
        _ram.WriteByte(0x134DA8, 112);

        // Act & Assert
        _sut.UpdateData();
        _sut.Residents.Select(resident => resident.Name).ShouldBe(["Koromon", "Kabuterimon"]);
        _sut.Residents[1].Hours.ShouldBeEmpty();

        _ram.WriteByte(0x1BDFCD + 219 / 8, 1 << 219 % 8);
        _sut.UpdateData();
        _sut.Residents.Select(resident => resident.Hours.Count).ShouldBe([24, 24]);
    }

    [Test]
    public void UpdateData_ShouldUseTheRightName_WhenTheWildMetalMamemonIsPlaced()
    {
        // Arrange: the game has the wrong name for it.
        Write(0x12CEB4 + 27 * 52, "MetalMamemon\0"u8);
        Write(0x12CEB4 + 149 * 52, "MetalGreymon\0"u8);
        _ram.WriteByte(0x1B1D30 + 11, 149);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Spawns[0].Name.ShouldBe("MetalMamemon");
    }

    [Test]
    public void UpdateData_ShouldShowThatItIsRecruited_WhenTheDigimonJoins()
    {
        // Arrange
        _sut.UpdateData();
        _sut.UpdateData();
        _ram.WriteByte(KUNEMON_TRIGGER_BYTE, 1 << 232 % 8);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Recruits.ShouldBe([new Recruit("Kunemon", true, false)]);
    }

    [Test]
    public void UpdateData_ShouldKeepEverything_WhenThePlayerIsInABattle()
    {
        // Arrange
        _sut.UpdateData();
        _ram.WriteByte(0x134F0A, 1);
        _ram.WriteByte(0x134DA8, SCREEN + 1);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Spawns.Count.ShouldBe(2);
        _sut.Recruits.Count.ShouldBe(1);
    }

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            _ram.WriteByte(offset++, value);
        }
    }
}