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

    // The item that the script below places.
    private const int PLACED_ITEM = 0x1B9ED8 + 27;
    private const double CHANCE = 0.03;

    private readonly Item _steak = new(40, "Steak");
    private readonly Item _happymushrm = new(69, "Happymushrm");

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
        Write(0x1269DC + 40 * 32, "Steak\0"u8);
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 110, 99, 0x19, 0, 0x0B, 0, 110, 2, 0x18, 0, 32, 0, 0x19, 0, 0x74, 69, 61, 0, 64, 0, 0xFE, 0]);

        for (int slot = 0; slot < 11; slot++)
        {
            WriteGroundItem(slot, 255);
        }

        _sut = new SpawnReader(_ram, FakeRam.Psx);
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void UpdateData_ShouldGiveTheAreaAndItsPossibleItems_WhenThePlayerIsOnAScreen()
    {
        // Act
        _sut.UpdateData();

        // Assert
        _sut.AreaName.ShouldBe("Native Forest");
        _sut.PossibleSpots.ShouldBe([new ItemSpot(_happymushrm, 61, 64, CHANCE)]);
        _sut.PossibleItems.ShouldBe([new PossibleItem(_happymushrm, CHANCE)]);
    }

    [Test]
    public void UpdateData_ShouldWaitForTheScript_WhenThePlayerEntersAnotherArea()
    {
        // Arrange
        _ram.WriteInt16(0x134FC2, SCRIPT + 1);

        // Act & Assert
        _sut.UpdateData();
        _sut.PossibleItems.ShouldBeEmpty();

        _ram.WriteInt16(0x134FC2, SCRIPT);
        _sut.UpdateData();
        _sut.PossibleItems.ShouldHaveSingleItem();
    }

    [Test]
    public void UpdateData_ShouldCorrectTheItems_WhenTheScriptWasStillLoading()
    {
        // Arrange
        _ram.WriteByte(PLACED_ITEM, 40);
        _sut.UpdateData();
        _ram.WriteByte(PLACED_ITEM, 69);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.PossibleSpots.ShouldBe([new ItemSpot(_happymushrm, 61, 64, CHANCE)]);
    }

    [Test]
    public void UpdateData_ShouldKeepTheItemsUntilTheNextScreen_WhenTheyAreRead()
    {
        // Arrange
        _sut.UpdateData();
        _sut.UpdateData();
        _ram.WriteByte(PLACED_ITEM, 40);

        // Act & Assert
        _sut.UpdateData();
        _sut.PossibleSpots.ShouldBe([new ItemSpot(_happymushrm, 61, 64, CHANCE)]);

        _ram.WriteByte(0x134DA8, SCREEN + 1);
        _sut.UpdateData();
        _sut.PossibleSpots.ShouldBe([new ItemSpot(_steak, 61, 64, CHANCE)]);
    }

    [TestCase(10000)]
    [TestCase(90000)]
    public void UpdateData_ShouldReadTheItemsAgain_WhenThePlayerLoadsASaveStateOnTheSameScreen(int playtime)
    {
        // Arrange
        _ram.WriteInt32(0x134F00, 50000);
        _sut.UpdateData();
        _sut.UpdateData();
        _ram.WriteByte(PLACED_ITEM, 40);

        // Act & Assert: normal play changes nothing, also during a battle.
        _ram.WriteInt32(0x134F00, 50200);
        _sut.UpdateData();
        _ram.WriteByte(0x134F0A, 1);
        _ram.WriteInt32(0x134F00, 50700);
        _sut.UpdateData();
        _ram.WriteByte(0x134F0A, 0);
        _ram.WriteInt32(0x134F00, 51200);
        _sut.UpdateData();
        _sut.PossibleSpots[0].Item.ShouldBe(_happymushrm);

        _ram.WriteInt32(0x134F00, playtime);
        _sut.UpdateData();
        _sut.PossibleSpots[0].Item.ShouldBe(_steak);
    }

    [Test]
    public void ItemsOnScreen_ShouldStayWithTheirScreen_WhileTheNextOneIsLoading()
    {
        // Arrange
        WriteGroundItem(0, 69);
        _sut.UpdateData();
        _ram.WriteByte(0x134DA8, SCREEN + 1);
        _ram.WriteInt16(0x134FC2, SCRIPT + 1);
        WriteGroundItem(0, 40);

        // Act & Assert
        _sut.UpdateData();
        _sut.Screen.ShouldBe(SCREEN);
        _sut.ItemsOnScreen.ShouldHaveSingleItem().Item.ShouldBe(_happymushrm);

        _ram.WriteInt16(0x134FC2, SCRIPT);
        _sut.UpdateData();
        _sut.Screen.ShouldBe((byte)(SCREEN + 1));
        _sut.ItemsOnScreen.ShouldHaveSingleItem().Item.ShouldBe(_steak);
    }

    [Test]
    public void UpdateData_ShouldFollowTheItemsOnTheGround_WhenTheyAppearAndArePickedUp()
    {
        // Act & Assert
        _sut.UpdateData();
        _sut.ItemsOnScreen.ShouldBeEmpty();

        WriteGroundItem(0, 69);
        WriteGroundItem(1, 40);
        WriteGroundItem(10, 40);
        _sut.UpdateData();
        _sut.ItemsOnScreen.ShouldBe([new ItemSpot(_happymushrm, 36, 0), new ItemSpot(_steak, 36, 1), new ItemSpot(_steak, 36, 10)]);

        WriteGroundItem(0, 255);
        _sut.UpdateData();
        _sut.ItemsOnScreen.ShouldBe([new ItemSpot(_steak, 36, 1), new ItemSpot(_steak, 36, 10)]);
    }

    [Test]
    public void UpdateData_ShouldKeepTheItems_WhenThePlayerIsInABattle()
    {
        // Arrange
        WriteGroundItem(0, 69);
        _sut.UpdateData();
        _ram.WriteByte(0x134F0A, 1);
        WriteGroundItem(0, 255);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.ItemsOnScreen.ShouldHaveSingleItem();
    }

    private void WriteGroundItem(int slot, byte item)
    {
        _ram.WriteByte(0x13D4E8 + slot * 16, item);
        _ram.WriteInt16(0x13D4EC + slot * 16, 36);
        _ram.WriteInt16(0x13D4EE + slot * 16, (short)slot);
    }

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            _ram.WriteByte(offset++, value);
        }
    }
}