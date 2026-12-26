using System.Text;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;
using SpawnReader = MemoryAccess.MemoryValues.World.ItemSpawns;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ItemSpawnsTests
{
    private const byte SCREEN = 109;
    private const byte SCRIPT = 105;

    // The highest roll that places the item, in the script below.
    private const int CHANCE = 0x1B9ED8 + 19;

    private FakeRam _ram = null!;
    private SpawnReader _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();
        _ram.WriteByte(0x134DA8, SCREEN);
        _ram.WriteInt16(0x134FC0, SCRIPT);
        _ram.WriteInt16(0x134FC2, SCRIPT);
        Write(0x1292D4 + SCREEN * 16 + 15, [2]);
        _ram.WriteInt32(0x1291BC + 2 * 4, 0x80128A34);
        Write(0x128A34, Encoding.ASCII.GetBytes("      Native Forest     \0"));
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 110, 99, 0x19, 0, 0x0B, 0, 110, 2, 0x18, 0, 32, 0, 0x19, 0, 0x74, 69, 61, 0, 64, 0, 0xFE, 0]);

        _sut = new SpawnReader(_ram, FakeRam.Psx);
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void UpdateData_ShouldGiveTheAreaAndItsItems_WhenThePlayerIsOnAScreen()
    {
        // Act
        _sut.UpdateData();

        // Assert
        _sut.AreaName.ShouldBe("Native Forest");
        _sut.Spawns.ShouldBe([new ItemSpawn("Happymushrm", 3)]);
    }

    [Test]
    public void UpdateData_ShouldWaitForTheScript_WhenThePlayerEntersAnotherArea()
    {
        // Arrange
        _ram.WriteInt16(0x134FC2, SCRIPT + 1);

        // Act & Assert
        _sut.UpdateData();
        _sut.Spawns.ShouldBeEmpty();

        _ram.WriteInt16(0x134FC2, SCRIPT);
        _sut.UpdateData();
        _sut.Spawns.ShouldHaveSingleItem();
    }

    [Test]
    public void UpdateData_ShouldCorrectTheItems_WhenTheScriptWasStillLoading()
    {
        // Arrange
        _ram.WriteByte(CHANCE, 0);
        _sut.UpdateData();
        _ram.WriteByte(CHANCE, 2);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Spawns[0].Chance.ShouldBe(3);
    }

    [Test]
    public void UpdateData_ShouldKeepTheItemsUntilTheNextScreen_WhenTheyAreRead()
    {
        // Arrange
        _sut.UpdateData();
        _sut.UpdateData();
        _ram.WriteByte(CHANCE, 9);

        // Act & Assert
        _sut.UpdateData();
        _sut.Spawns[0].Chance.ShouldBe(3);

        _ram.WriteByte(0x134DA8, SCREEN + 1);
        _sut.UpdateData();
        _sut.Spawns[0].Chance.ShouldBe(10);
    }

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            _ram.WriteByte(offset++, value);
        }
    }
}