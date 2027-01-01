using Shared.Services.Events;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ScreenMapTests
{
    private const int FILE = 0x10000;
    private const int PALETTE = FILE + 8;
    private const int FIRST_PART = 0x20000;
    private const int THIRD_PART = 0x30000;
    private const int PALETTE_COUNT = FILE + 4;
    private const int SCREEN = 0x134DA8;
    private const int BLACK_SCREEN = 0x134CB0;
    private const int GAME_STATE = 0x134F0A;
    private const int COLUMNS = 0x150C3C;
    private const int RED = unchecked((int)0xFFFF0000);
    private const int GREEN = unchecked((int)0xFF00FF00);
    private const int BLUE = unchecked((int)0xFF0000FF);

    private FakeRam _ram = null!;
    private ScreenMap _sut = null!;

    [SetUp]
    public void SetUp()
    {
        // 2 by 2 parts, of which the second and fourth have no picture.
        _ram = new FakeRam();
        _ram.WriteByte(COLUMNS, 2);
        _ram.WriteByte(COLUMNS + 1, 2);
        _ram.WriteInt32(PALETTE_COUNT, 3);
        _ram.WriteByte(SCREEN, 109);
        _ram.WriteInt32(0x12F344, unchecked((int)0x8015576C));
        _ram.WriteInt32(0x150C70, unchecked((int)0x80000000) | PALETTE);
        _ram.WriteInt16(PALETTE, 0x001F);
        _ram.WriteInt16(PALETTE + 2, 0x03E0);
        _ram.WriteInt16(PALETTE + 4, 0x7C00);
        WritePart(0, FIRST_PART, 0);
        WritePart(1, 0, -1);
        WritePart(2, THIRD_PART, 1);
        WritePart(3, 0, -1);
        _ram.WriteByte(FIRST_PART + 1, 1);
        _ram.WriteByte(THIRD_PART + 128, 2);

        // The camera of the first screen of Native Forest.
        short[] rotation = [4098, 0, 0, 0, 2852, -2962, 0, 2960, 2853];

        for (int i = 0; i < rotation.Length; i++)
        {
            _ram.WriteInt16(0x136F84 + i * 2, rotation[i]);
        }

        _ram.WriteInt32(0x136F9C, -8);
        _ram.WriteInt32(0x136FA0, 9456);
        _ram.WriteInt32(0x134ED4, 1511);

        _sut = new ScreenMap(_ram, FakeRam.Psx);
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void UpdateData_ShouldPutThePartsTogether_WhenAScreenIsLoaded()
    {
        // Act
        _sut.UpdateData();

        // Assert
        _sut.Picture.Width.ShouldBe(256);
        _sut.Picture.Height.ShouldBe(256);
        _sut.Picture.Pixels[0].ShouldBe(RED);
        _sut.Picture.Pixels[1].ShouldBe(GREEN);
        _sut.Picture.Pixels[128].ShouldBe(0);
        _sut.Picture.Pixels[128 * 256].ShouldBe(RED);
        _sut.Picture.Pixels[129 * 256].ShouldBe(BLUE);
        _sut.Picture.Pixels[^1].ShouldBe(0);
    }

    [Test]
    public void UpdateData_ShouldOnlyMakeANewPicture_WhenSomethingChanged()
    {
        // Arrange
        _sut.UpdateData();
        int[] pixels = _sut.Picture.Pixels;

        // Act & Assert
        _sut.UpdateData();
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);

        _ram.WriteByte(THIRD_PART, 1);
        _sut.UpdateData();
        _sut.Picture.Pixels[128 * 256].ShouldBe(GREEN);
    }

    [TestCase(3, 500)]
    [TestCase(1, 0)]
    public void Digimon_ShouldHaveTheAreaAroundTheirOwnPlace_WhenTheyChargeAtThePlayer(byte behavior, int expectedRange)
    {
        // Arrange: the second Digimon of the screen, which has walked away from its place.
        _ram.WriteInt32(0x12F350, unchecked((int)0x80155890));
        _ram.WriteInt32(0x155890, 74);
        _ram.WriteByte(0x155890 + 0x34, 1);
        _ram.WriteInt32(0x155890 + 4, unchecked((int)0x801B0000));
        _ram.WriteInt32(0x1B0000 + 0x78, 900);
        _ram.WriteInt16(0x13CCBC, -300);
        _ram.WriteInt16(0x13CCBC + 4, 200);
        _ram.WriteInt16(0x13CCBC + 12, 500);
        _ram.WriteByte(0x13CCBC + 20, behavior);

        // Act
        _sut.UpdateData();

        // Assert
        MapDigimon digimon = _sut.Picture.Digimon.ShouldHaveSingleItem();
        digimon.X.ShouldBe(900);
        digimon.ChargeArea.Range.ShouldBe(expectedRange);
        digimon.ChargeArea.Corners.ShouldBe(expectedRange == 0 ? [] : [(-800, -300), (200, -300), (200, 700), (-800, 700)]);
    }

    [Test]
    public void UpdateData_ShouldGiveNoPicture_WhenTheGameLoadsAnotherScreen()
    {
        // Arrange
        _sut.UpdateData();
        _ram.WriteInt32(PALETTE_COUNT, 1234);
        _ram.WriteByte(SCREEN, 110);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Picture.Width.ShouldBe(0);
        _sut.Picture.Pixels.ShouldBeEmpty();
    }

    [Test]
    public void GetPosition_ShouldFollowTheCamera_WhenAScreenIsLoaded()
    {
        // Arrange
        _sut.UpdateData();

        // Act
        (double x, double y) = _sut.Picture.GetTilePosition(36, 44);

        // Assert: left of and above the middle, which is 128,128 here.
        x.ShouldBe(128 - 207, 1);
        y.ShouldBe(128 - 62, 1);
    }

    [Test]
    public void GetPlayerPosition_ShouldFollowThePlayer_WhenThePlayerWalks()
    {
        // Arrange: from the middle of the screen to the middle of tile 36,44.
        _ram.WriteInt32(0x155770, unchecked((int)0x801A07E8));
        _sut.UpdateData();
        int[] pixels = _sut.Picture.Pixels;
        _sut.Picture.GetPlayerPosition().ShouldBe((128, 128 - 8d * 1511 / 9456));

        // Act
        _ram.WriteInt32(0x1A07E8 + 0x78, -1350);
        _ram.WriteInt32(0x1A07E8 + 0x80, 550);
        _sut.UpdateData();

        // Assert
        _sut.Picture.GetPlayerPosition().ShouldBe(_sut.Picture.GetTilePosition(36, 44));
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);
    }

    [Test]
    public void UpdateData_ShouldGiveTheOtherDigimon_WhenTheyAreNotDefeated()
    {
        // Arrange
        _ram.WriteInt32(0x12CEB4 + 74 * 52, BitConverter.ToInt32("Doku"u8));
        WriteDigimon(2, 74, -1350, 550, true);
        WriteDigimon(3, 74, 100, 100, false);

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Picture.Digimon.ShouldBe([new MapDigimon("Doku", -1350, 550, ChargeArea.None)]);
        _sut.Picture.GetPosition(_sut.Picture.Digimon[0]).ShouldBe(_sut.Picture.GetTilePosition(36, 44));
    }

    [Test]
    public void UpdatePositions_ShouldMoveEveryoneButKeepThePicture_WhenTheyWalk()
    {
        // Arrange
        WriteDigimon(2, 74, 0, 0, true);
        _ram.WriteInt32(0x155770, unchecked((int)0x801A07E8));
        _sut.UpdateData();
        int[] pixels = _sut.Picture.Pixels;

        // Act
        _ram.WriteInt32(0x1A07E8 + 0x78, -1350);
        _ram.WriteInt32(0x1A07E8 + 0x80, 550);
        WriteDigimon(2, 74, -1350, 550, true);
        _ram.WriteByte(FIRST_PART, 2);
        _sut.UpdatePositions();

        // Assert
        _sut.Picture.GetPlayerPosition().ShouldBe(_sut.Picture.GetTilePosition(36, 44));
        _sut.Picture.Digimon.ShouldHaveSingleItem().X.ShouldBe(-1350);
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);
    }

    // A battle, another screen, and the same screen that is loaded again after a battle.
    [TestCase(GAME_STATE, 1)]
    [TestCase(SCREEN, 110)]
    [TestCase(PALETTE_COUNT, 100)]
    public void UpdatePositions_ShouldKeepEveryoneInPlace_WhenTheScreenIsNotThere(int offset, byte value)
    {
        // Arrange
        WriteDigimon(2, 74, -1350, 550, true);
        _sut.UpdateData();

        // Act
        _ram.WriteByte(offset, value);
        WriteDigimon(2, 74, 100, 100, true);
        _sut.UpdatePositions();

        // Assert
        _sut.Picture.Digimon.ShouldHaveSingleItem().X.ShouldBe(-1350);
    }

    [Test]
    public void UpdateData_ShouldKeepEverythingAsItWas_WhenABattleStarts()
    {
        // Arrange
        WriteDigimon(2, 74, -1350, 550, true);
        _sut.UpdateData();
        int[] pixels = _sut.Picture.Pixels;

        // Act: the game puts other data in the place of the picture.
        _ram.WriteByte(GAME_STATE, 1);
        _ram.WriteInt32(PALETTE_COUNT, 274);
        _ram.WriteByte(FIRST_PART, 2);
        WriteDigimon(2, 74, 100, 100, false);
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);
        _sut.Picture.Digimon.ShouldHaveSingleItem().X.ShouldBe(-1350);

        // Act: the battle is over, and the picture is loaded again.
        _ram.WriteByte(GAME_STATE, 0);
        _sut.UpdateData();
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);
        _sut.Picture.Digimon.ShouldHaveSingleItem();

        _ram.WriteInt32(PALETTE_COUNT, 3);
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels[0].ShouldBe(BLUE);
        _sut.Picture.Digimon.ShouldBeEmpty();
    }

    [Test]
    public void UpdateData_ShouldKeepThePreviousScreen_WhenThePartsOfTheNextOneAreStillLoading()
    {
        // Arrange
        _sut.UpdateData();
        int[] pixels = _sut.Picture.Pixels;

        // Act: the Digimon of the next screen are there before its picture.
        _ram.WriteByte(SCREEN, 110);
        WriteDigimon(2, 74, 100, 100, true);
        WritePart(0, 0, 0);
        WritePart(2, 0, 1);
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels.ShouldBeSameAs(pixels);
        _sut.Picture.Digimon.ShouldBeEmpty();

        // Act
        WritePart(0, THIRD_PART + 128, 0);
        WritePart(2, FIRST_PART, 1);
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels[0].ShouldBe(BLUE);
        _sut.Picture.Digimon.ShouldHaveSingleItem();
    }

    [Test]
    public void Update_ShouldKeepEverythingAsItWas_WhenTheGameChangesTheScreenWhileItIsBlack()
    {
        // Arrange
        WriteDigimon(2, 74, -1350, 550, true);
        _sut.UpdateData();
        ScreenPicture picture = _sut.Picture;

        // Act: the game already moves everyone to their places on the next screen.
        _ram.WriteByte(BLACK_SCREEN, 20);
        _ram.WriteInt32(0x136FA0, 4000);
        WriteDigimon(2, 74, 100, 100, true);
        _sut.UpdatePositions();
        _sut.UpdateData();

        // Assert
        _sut.Picture.ShouldBeSameAs(picture);

        // Act: the next screen just became visible, but what was read of it can still be old.
        _ram.WriteByte(BLACK_SCREEN, 0);
        _ram.WriteByte(SCREEN, 110);
        _sut.UpdatePositions();
        _sut.UpdateData();

        // Assert
        _sut.Picture.ShouldBeSameAs(picture);
    }

    [Test]
    public void Interval_ShouldShowTheNextScreen_WhenItIsVisibleAgain()
    {
        // Arrange
        _sut.UpdateData();
        ScreenPicture picture = _sut.Picture;
        _ram.WriteByte(BLACK_SCREEN, 20);
        _sut.UpdateData();
        WriteDigimon(2, 74, 100, 100, true);
        _ram.WriteByte(SCREEN, 110);
        _ram.WriteByte(BLACK_SCREEN, 0);

        // Act
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        bool isShown = UiThread.TryWaitUntil(() => !ReferenceEquals(_sut.Picture, picture), timeoutSeconds: 5);
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Assert
        isShown.ShouldBeTrue();
        _sut.Picture.Digimon.ShouldHaveSingleItem().X.ShouldBe(100);
    }

    [Test]
    public void Picture_ShouldNotChange_WhenThePageStillUsesItOnTheNextScreen()
    {
        // Arrange
        _sut.UpdateData();
        ScreenPicture picture = _sut.Picture;
        (double X, double Y) player = picture.GetPlayerPosition();

        // Act: the next screen is smaller and has another camera.
        _ram.WriteByte(SCREEN, 218);
        _ram.WriteByte(COLUMNS + 1, 1);
        _ram.WriteInt32(0x134ED4, 100);
        _ram.WriteInt32(0x136FA0, 4000);
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels.Length.ShouldBe(256 * 128);
        picture.Height.ShouldBe(256);
        picture.Pixels.Length.ShouldBe(256 * 256);
        picture.GetPlayerPosition().ShouldBe(player);
    }

    private void WriteDigimon(int index, int id, int x, int z, bool isVisible)
    {
        int character = 0x155828 + index * 0x68;
        int model = 0x1E0000 + index * 0x88;
        _ram.WriteInt32(0x12F344 + index * 4, character);
        _ram.WriteInt32(character, id);
        _ram.WriteInt32(character + 4, model);
        _ram.WriteByte(character + 0x34, (byte)(isVisible ? 1 : 0));
        _ram.WriteInt32(model + 0x78, x);
        _ram.WriteInt32(model + 0x80, z);
    }

    private void WritePart(int index, int pointer, short id)
    {
        _ram.WriteInt32(0x14F084 + index * 20, pointer);
        _ram.WriteInt16(0x14F088 + index * 20, id);
    }

    [Test]
    public void UpdateData_ShouldOnlyTellIt_WhenSomethingChanged()
    {
        // Arrange
        int signals = 0;
        using IDisposable subscription = EmulatorLinkEventHub.ScreenMapSynchronizedObservable.Subscribe(_ => signals++);
        WriteDigimon(2, 74, 0, 0, true);
        _ram.WriteInt32(0x155770, unchecked((int)0x801A07E8));

        // Act & Assert
        ShouldTell(_sut.UpdateData, 1);
        ShouldTell(_sut.UpdateData, 0);
        ShouldTell(_sut.UpdatePositions, 0);

        // Only the player walks, and then only the Digimon.
        _ram.WriteInt32(0x1A07E8 + 0x78, 10);
        ShouldTell(_sut.UpdatePositions, 1);
        ShouldTell(_sut.UpdateData, 0);
        WriteDigimon(2, 74, 20, 0, true);
        ShouldTell(_sut.UpdatePositions, 1);
        ShouldTell(_sut.UpdatePositions, 0);
        _ram.WriteInt32(0x1A07E8 + 0x80, 10);
        ShouldTell(_sut.UpdateData, 1);
        WriteDigimon(2, 74, 20, 30, true);
        ShouldTell(_sut.UpdateData, 1);

        // Another version of the same screen.
        _ram.WriteByte(SCREEN, 110);
        ShouldTell(_sut.UpdateData, 1);
        _sut.Picture.Screen.ShouldBe((byte)110);

        void ShouldTell(Action update, int expected)
        {
            signals = 0;
            update();
            signals.ShouldBe(expected);
        }
    }

    // Columns, rows and palettes.
    [TestCase(7, 5, 3, true)]
    [TestCase(6, 6, 3, false)]
    [TestCase(2, 2, 1, true)]
    [TestCase(2, 2, 5, true)]
    [TestCase(2, 2, 6, false)]
    [TestCase(2, 2, 0, false)]
    [TestCase(0, 2, 3, false)]
    public void UpdateData_ShouldOnlyGiveAPicture_WhenItsSizeIsPossible(byte columns, byte rows, int palettes, bool expected)
    {
        // Arrange
        for (int part = 0; part < 36; part++)
        {
            WritePart(part, 0, -1);
        }

        _ram.WriteByte(COLUMNS, columns);
        _ram.WriteByte(COLUMNS + 1, rows);
        _ram.WriteInt32(PALETTE_COUNT, palettes);

        // Act
        _sut.UpdateData();

        // Assert
        (_sut.Picture.Width, _sut.Picture.Height).ShouldBe(expected ? (columns * 128, rows * 128) : (0, 0));
    }

    // One of the sizes is still that of the previous screen, or a part is not there yet.
    [TestCase(COLUMNS, 3)]
    [TestCase(COLUMNS + 1, 3)]
    [TestCase(0x14F084 + 2 * 20 + 2, 0)]
    public void UpdatePositions_ShouldKeepEveryoneInPlace_WhenThePictureIsBeingLoadedAgain(int offset, byte value)
    {
        // Arrange
        WriteDigimon(2, 74, -1350, 550, true);
        _sut.UpdateData();

        // Act
        _ram.WriteByte(offset, value);
        WriteDigimon(2, 74, 100, 100, true);
        _sut.UpdatePositions();

        // Assert
        _sut.Picture.Digimon.ShouldHaveSingleItem().X.ShouldBe(-1350);
    }

    [Test]
    public void Pixels_ShouldHaveTheExactColor_WhenItIsAMixture()
    {
        // Arrange: red 1, green 16 and blue 30, all of 31. The highest bit is no color.
        _ram.WriteInt16(PALETTE, unchecked((short)(0x8000 | 30 << 10 | 16 << 5 | 1)));

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Picture.Pixels[0].ShouldBe(unchecked((int)0xFF0883F6));
    }
}