using System.Text;
using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class GameDiscTests
{
    [TestCase(true)]
    [TestCase(false)]
    public void Screens_ShouldHaveEveryScreen_WhenTheFileIsAnImageOfTheGame(bool isRaw)
    {
        // Arrange
        using FakeDisc disc = new(isRaw);

        // Act
        GameDisc sut = new(disc.Path);

        // Assert
        sut.Screens.ShouldBe([new DiscScreen(1, "Forest", "ONE"), new DiscScreen(2, "Forest", "TWO"), new DiscScreen(3, "Canyon", "THREE")]);
    }

    [Test]
    public void Constructor_ShouldThrow_WhenTheFileCannotBeUsed()
    {
        // Arrange
        using FakeDisc europe = new(programName: "SLES_029.14");
        using FakeDisc japan = new(programName: "SLPS_017.97");
        string text = Path.GetTempFileName();
        File.WriteAllText(text, "This is a text.");

        // Act
        Action openEurope = () => _ = new GameDisc(europe.Path);
        Action openJapan = () => _ = new GameDisc(japan.Path);
        Action openText = () => _ = new GameDisc(text);
        Action openNothing = () => _ = new GameDisc(text + ".missing");

        // Assert
        openEurope.ShouldThrow<InvalidDataException>().Message.ShouldBe("This is the PAL version.");
        openText.ShouldThrow<InvalidDataException>().Message.ShouldBe("This file is not an image of a disc.");
        openJapan.ShouldThrow<InvalidDataException>().Message.ShouldBe("This is the Japanese version.");
        openNothing.ShouldThrow<IOException>();
        File.Delete(text);
    }

    [Test]
    public void Constructor_ShouldThrow_WhenTheFileIsDamaged()
    {
        // Arrange: the folders are there, but the files are not.
        using FakeDisc disc = new();
        File.WriteAllBytes(disc.Path, File.ReadAllBytes(disc.Path)[..(20 * 2352)]);

        // Act
        Action act = () => _ = new GameDisc(disc.Path);

        // Assert
        act.ShouldThrow<InvalidDataException>().Message.ShouldBe("This file is damaged.");
    }

    [Test]
    public void Read_ShouldThrowIOException_WhenTheFileIsReplacedByADamagedOne()
    {
        // Arrange
        using FakeDisc disc = new();
        GameDisc sut = new(disc.Path);
        File.WriteAllBytes(disc.Path, new byte[new FileInfo(disc.Path).Length]);

        // Act
        Action readScreen = () => sut.ReadScreen(FakeDisc.FIRST_SCREEN, null);
        Action readConnections = () => sut.ReadConnections(sut.Screens);

        // Assert
        readScreen.ShouldThrow<IOException>();
        readConnections.ShouldThrow<IOException>();
    }

    [Test]
    public void ReadScreen_ShouldGiveEverything_WhenThereIsNoConnection()
    {
        // Act
        ScreenDetails screen = Read(FakeDisc.FIRST_SCREEN, null);

        // Assert
        screen.Items.Items.ShouldBe([new PossibleItem(new Item(40, "Steak"), 1)]);
        screen.Recruits.ShouldBe([new Recruit("Agumon", null, false)]);
        screen.Residents.ShouldBeEmpty();
        screen.Spawns.Where(spawn => spawn.IsEnemy).Select(spawn => spawn.Name).ShouldBe(["Weedmon", "Goburimon"], ignoreOrder: true);
        screen.Spawns.Single(spawn => spawn.Name == "Goburimon").Hours.ShouldBe(Enumerable.Range(7, 12));
        screen.Spawns.ShouldAllBe(spawn => spawn.Chance == 1);
        screen.OtherRecruits.ShouldBeEmpty();
        screen.Moves.ShouldAllBe(move => move.Name == "Spit Fire" && move.Status == MoveStatus.Unknown);
        screen.Digimon.Select(placed => placed.Name).ShouldBe(["Goburimon", "Weedmon", "Agumon"]);
        screen.Digimon[0].Chances.Index().Where(hour => hour.Item > 0).Select(hour => hour.Index).ShouldBe(Enumerable.Range(7, 12));
        screen.Digimon[2].Chances.ShouldAllBe(chance => chance == 1);
    }

    [Test]
    public void ReadScreen_ShouldGiveTheMovement_WhenADigimonWalksOrCharges()
    {
        // Act
        ScreenDetails screen = Read(FakeDisc.FIRST_SCREEN, null);

        // Assert: Weedmon only looks at the player, and the points of Agumon are so close together that it walks in circles.
        screen.Digimon.Select(placed => (placed.Place.X, placed.Place.Z)).ShouldBe([(0, 0), (500, 0), (-500, 0)]);
        screen.Digimon.Select(placed => placed.Place.ChargeArea.Range).ShouldBe([100, 0, 0]);
        screen.Digimon[0].Place.Route.ShouldBe([(500, 0), (500, 500)]);
        screen.Digimon[1].Place.Route.ShouldBeEmpty();
        screen.Digimon[2].Place.Route.ShouldBeEmpty();
        screen.Digimon.Select(placed => placed.Place.CircleRange).ShouldBe([0, 0, 150]);
    }

    [Test]
    public void ReadConnections_ShouldTellWhichScreensAreBehindTheDoors_WhenTheyAreInTheList()
    {
        // Arrange
        using FakeDisc disc = new();
        GameDisc sut = new(disc.Path);

        // Act
        IReadOnlyList<ScreenConnection> connections = sut.ReadConnections(sut.Screens);

        // Assert: the last one is in the script, for a door without a place, so its place comes from the way back.
        connections.Select(connection => (connection.From, connection.To)).ShouldBe([((byte)1, (byte)2), ((byte)2, (byte)1), ((byte)2, (byte)1)]);
        connections[0].X.ShouldBeGreaterThan(0);
        connections[1].X.ShouldBe(-connections[0].X, 0.001);
        connections[2].Exit.ShouldBe(connections[0].Entrance);
        connections.ShouldAllBe(connection => Math.Abs(connection.Y) < 0.1);
        sut.ReadConnections([sut.Screens[0]]).ShouldBeEmpty();
    }

    [Test]
    public void ReadScreen_ShouldGiveThePicture_WhenItHasMoreThanOnePart()
    {
        // Act
        ScreenPicture picture = Read(FakeDisc.FIRST_SCREEN, null).Picture;

        // Assert: red on the left and blue on the right.
        (picture.Width, picture.Height).ShouldBe((256, 128));
        picture.Pixels[0].ShouldBe(unchecked((int)0xFFFF0000));
        picture.Pixels[255].ShouldBe(unchecked((int)0xFF0000FF));
        picture.GetPosition(0, 0).ShouldBe((128, 64));
    }

    [Test]
    public void ReadScreen_ShouldOnlyTellWhoIsRecruited_WhenThePlayerHasProgress()
    {
        // Act
        ScreenDetails screen = Read(FakeDisc.FIRST_SCREEN, new Progress(trigger => trigger == FakeDisc.AGUMON_TRIGGER, new Partner(FakeDisc.AGUMON, [4, 0, 0, 0, 0, 0, 0, 0])));

        // Assert
        screen.Recruits.ShouldBe([new Recruit("Agumon", true, false)]);
        screen.Moves.ShouldAllBe(move => move.Status == MoveStatus.Learned);
        screen.Digimon.Select(placed => placed.Name).ShouldBe(["Goburimon", "Weedmon", "Agumon"]);
    }

    [TestCase(true, 24)]
    [TestCase(false, 12)]
    public void ReadScreen_ShouldTellAtWhichHoursADigimonIsThere_WhenThatDependsOnTheProgress(bool hasJoined, int expectedHours)
    {
        // Arrange
        using FakeDisc disc = new(staysAtNight: true);

        // Act
        PlacedDigimon goburimon = new GameDisc(disc.Path).ReadScreen(FakeDisc.FIRST_SCREEN, new Progress(trigger => hasJoined && trigger == FakeDisc.AGUMON_TRIGGER, null)).Digimon.Single(placed => placed.Name == "Goburimon");

        // Assert
        goburimon.Chances.ShouldAllBe(chance => chance == 1);
        goburimon.IsAvailable.Count(isAvailable => isAvailable).ShouldBe(expectedHours);
        goburimon.IsAvailable[12].ShouldBeTrue();
    }

    [TestCase(false, 0)]
    [TestCase(true, 12)]
    public void ReadScreen_ShouldOnlyHaveAResidentWhoJoined_WhenTheScreenIsInTheCity(bool hasJoined, int expectedHours)
    {
        // Arrange
        using FakeDisc disc = new(isInCity: true);
        GameDisc sut = new(disc.Path);

        // Act
        ScreenDetails screen = sut.ReadScreen(FakeDisc.CITY_SCREEN, new Progress(trigger => hasJoined && trigger == FakeDisc.BETAMON_TRIGGER, null));

        // Assert: Agumon joins on this screen, so it is there before that, and Goburimon can never join.
        screen.Residents.Select(resident => resident.Name).ShouldBe(["Agumon"]);
        screen.Digimon.Select(placed => (placed.Name, placed.IsAvailable.Count(isAvailable => isAvailable))).ShouldBe([("Goburimon", 12), ("Betamon", expectedHours), ("Agumon", 24)]);
        sut.ReadScreen(FakeDisc.CITY_SCREEN, null).Digimon.ShouldAllBe(placed => placed.IsAvailable.All(isAvailable => isAvailable));
    }

    [Test]
    public void ReadScreen_ShouldLeaveOutTheDigimonOfTheIntro_WhateverThePlayerHasDone()
    {
        // Assert
        Read(2, null).Spawns.ShouldBeEmpty();
        Read(2, new Progress(_ => false, null)).Spawns.ShouldBeEmpty();
    }

    [Test]
    public void ReadScreen_ShouldBeEmpty_WhenTheScreenHasNothing()
    {
        // Act
        ScreenDetails screen = Read(2, null);

        // Assert
        (screen.Items.Items.Count, screen.Spawns.Count, screen.Recruits.Count, screen.Digimon.Count).ShouldBe((0, 0, 0, 0));
        screen.Picture.Width.ShouldBe(256);
    }

    private static ScreenDetails Read(byte screen, Progress? progress)
    {
        using FakeDisc disc = new();

        return new GameDisc(disc.Path).ReadScreen(screen, progress);
    }

    [Test]
    public void Constructor_ShouldThrow_WhenTheDiscIsOfAnotherGameOrAnUnknownVersion()
    {
        // Arrange
        using FakeDisc unknown = new(programName: "SLUS_999.99");
        using FakeDisc other = new();
        Replace(other.Path, "MAPHEAD.SCN", "OTHERGAME.X");

        // Act
        Action openUnknown = () => _ = new GameDisc(unknown.Path);
        Action openOther = () => _ = new GameDisc(other.Path);

        // Assert
        openUnknown.ShouldThrow<InvalidDataException>().Message.ShouldBe("This is an unknown version of Digimon World.");
        openOther.ShouldThrow<InvalidDataException>().Message.ShouldBe("This file is not Digimon World.");
    }

    [Test]
    [CancelAfter(5000)]
    public void Constructor_ShouldNotGoOnForever_WhenAFolderIsInsideItself()
    {
        // Arrange: the folder "MAP" is the main folder again, so its files are gone.
        using FakeDisc disc = new(isRaw: false);
        byte[] image = File.ReadAllBytes(disc.Path);
        int name = image.AsSpan().IndexOf("\u0003MAP"u8);
        image[name - 32 + 2] = 18;
        File.WriteAllBytes(disc.Path, image);

        // Act
        Action act = () => _ = new GameDisc(disc.Path);

        // Assert
        act.ShouldThrow<InvalidDataException>().Message.ShouldBe("This file is not Digimon World.");
    }

    private static void Replace(string path, string text, string replacement)
    {
        byte[] image = File.ReadAllBytes(path);
        Encoding.ASCII.GetBytes(replacement).CopyTo(image, image.AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)));
        File.WriteAllBytes(path, image);
    }

    [TestCase(3)]
    [TestCase(50)]
    public void ReadScreen_ShouldOnlyGiveThePlaceOfTheFile_WhenTheScriptPlacesARecruitThatIsNotThere(int place)
    {
        // Arrange: the script counts further than the number of places.
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, [0x47, FakeDisc.AGUMON, 2, 0, 0xFE], [0x47, FakeDisc.AGUMON, (byte)place, 0, 0xFE]);

        // Act
        ScreenDetails screen = new GameDisc(disc.Path).ReadScreen(FakeDisc.FIRST_SCREEN, null);

        // Assert
        screen.Digimon.Select(placed => placed.Name).ShouldBe(["Goburimon", "Weedmon"]);
        screen.OtherRecruits.Select(recruit => (recruit.Name, recruit.Place.X)).ShouldBe([("Agumon", -500)]);
    }

    [TestCase(-1, false)]
    [TestCase(0, true)]
    [TestCase(179, true)]
    [TestCase(180, false)]
    public void ReadScreen_ShouldLeaveOutADigimon_WhenItsNumberIsImpossible(int digimon, bool isThere)
    {
        // Arrange: Weedmon with its behavior and place.
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, [FakeDisc.WEEDMON, 0, 2, 0, 500 & 0xFF, 500 >> 8], [(byte)digimon, (byte)(digimon >> 8), 2, 0, 500 & 0xFF, 500 >> 8]);

        // Act
        ScreenDetails screen = new GameDisc(disc.Path).ReadScreen(FakeDisc.FIRST_SCREEN, null);

        // Assert
        screen.Digimon.Any(placed => placed.Place.X == 500).ShouldBe(isThere);
    }

    [Test]
    public void ReadScreen_ShouldTellThatARecruitCannotComeYet_WhenTheScriptWaitsForSomething()
    {
        // Arrange: Agumon only comes after the player has done something else.
        const byte OTHER_TRIGGER = 100;
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, [0x0A, 0, 107, 7, 0x8D, 0, 107, 19], [0x00, 0, OTHER_TRIGGER, 0, 0x8D, 0, 107, 24]);
        FakeDisc.Change(disc.Path, [0x47, FakeDisc.GOBURIMON, 0, 1], [0x47, FakeDisc.AGUMON, 2, 0]);
        FakeDisc.Change(disc.Path, [0x47, FakeDisc.AGUMON, 2, 0, 0xFE], [0x47, FakeDisc.GOBURIMON, 0, 1, 0xFE]);
        GameDisc sut = new(disc.Path);

        // Act & Assert
        sut.ReadScreen(FakeDisc.FIRST_SCREEN, null).Recruits.Single().IsAvailable.ShouldBeTrue();
        sut.ReadScreen(FakeDisc.FIRST_SCREEN, new Progress(_ => false, null)).Recruits.Single().IsAvailable.ShouldBeFalse();
        sut.ReadScreen(FakeDisc.FIRST_SCREEN, new Progress(trigger => trigger == OTHER_TRIGGER, null)).Recruits.Single().IsAvailable.ShouldBeTrue();
    }

    // The last door has number 9.
    [TestCase(10)]
    [TestCase(99)]
    public void ReadConnections_ShouldNotKnowTheEntrance_WhenTheScriptGoesToADoorThatIsNotThere(int door)
    {
        // Arrange
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, [0x4B, FakeDisc.FIRST_SCREEN, 0, 0xFF], [0x4B, FakeDisc.FIRST_SCREEN, (byte)door, 0xFF]);
        GameDisc sut = new(disc.Path);

        // Act
        IReadOnlyList<ScreenConnection> connections = sut.ReadConnections(sut.Screens);

        // Assert
        connections[2].Entrance.ShouldBeNull();
        connections[1].Entrance.ShouldNotBeNull();
    }

    [Test]
    public void ReadConnections_ShouldUseTheWayBack_WhenTheSectionHasNoDoorOrTheWrongOne()
    {
        // Arrange: section 61 would be the eleventh door, and in the other file the second door is on the wrong side.
        using FakeDisc noDoor = new(isRaw: false);
        using FakeDisc wrongDoor = new(isRaw: false);
        FakeDisc.Change(noDoor.Path, [0, 0, 52, 0, 8, 0], [0, 0, 61, 0, 8, 0]);
        FakeDisc.Change(wrongDoor.Path, [unchecked((byte)-400), 400 >> 8 ^ 0xFF, 0, 0], [unchecked((byte)-400), 400 >> 8 ^ 0xFF, 144, 1]);

        foreach (FakeDisc disc in new[] { noDoor, wrongDoor })
        {
            GameDisc sut = new(disc.Path);

            // Act
            IReadOnlyList<ScreenConnection> connections = sut.ReadConnections(sut.Screens);

            // Assert
            connections[2].Exit.ShouldBe(connections[0].Entrance);
            connections[2].Exit!.X.ShouldBeLessThan(0);
        }
    }

    [TestCase(-300)]
    [TestCase(300)]
    public void ReadConnections_ShouldGiveThePlaceOfADoorOnThePicture_WhenItIsNotInTheMiddle(int z)
    {
        // Arrange: the Z of the first door comes 40 bytes after its X.
        using FakeDisc disc = new(isRaw: false);
        byte[] door = [400 & 0xFF, 400 >> 8, .. new byte[38]];
        FakeDisc.Change(disc.Path, [.. door, 0, 0], [.. door, (byte)z, (byte)(z >> 8)]);
        GameDisc sut = new(disc.Path);
        ScreenPicture picture = sut.ReadPicture(FakeDisc.FIRST_SCREEN);
        (double x, double y) = picture.GetPosition(400, z);

        // Act
        PicturePoint exit = sut.ReadConnections(sut.Screens)[0].Exit!;

        // Assert
        exit.X.ShouldBe(Math.Clamp(x / 256 - 0.5, -0.5, 0.5), 0.0001);
        exit.Y.ShouldBe(Math.Clamp(y / 128 - 0.5, -0.5, 0.5), 0.0001);
        Math.Abs(exit.Y).ShouldBeGreaterThan(0.01);
    }

    [TestCase(-1)]
    [TestCase(2)]
    public void ReadPicture_ShouldLeaveAPartEmpty_WhenItIsNotInTheFile(int part)
    {
        // Arrange: two columns and one row, with the parts 0 and 1.
        using FakeDisc disc = new(isRaw: false);
        byte[] size = [2, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0];
        FakeDisc.Change(disc.Path, [.. size, 1, 0, 0, 0], [.. size, .. BitConverter.GetBytes(part)]);

        // Act
        ScreenPicture picture = new GameDisc(disc.Path).ReadPicture(FakeDisc.FIRST_SCREEN);

        // Assert
        picture.Pixels[0].ShouldBe(unchecked((int)0xFFFF0000));
        picture.Pixels[128].ShouldNotBe(unchecked((int)0xFF0000FF));
    }

    [Test]
    public void ReadConnections_ShouldGiveTheDoorsOfTheScript_WhenThereIsNoWayBack()
    {
        // Arrange: the door of the first screen leads nowhere, and its fourth one is on the left. The script of the second screen goes from its second door, on the right, to that one.
        using FakeDisc disc = new(isRaw: false);
        byte[] noDoors = Enumerable.Repeat((byte)0xFF, 18).ToArray();
        FakeDisc.Change(disc.Path, [2, 0, .. noDoors], [0xFF, 0xFF, .. noDoors]);
        FakeDisc.Change(disc.Path, [400 & 0xFF, 400 >> 8, 0, 0, 0, 0, 0, 0], [400 & 0xFF, 400 >> 8, 0, 0, 0, 0, unchecked((byte)-300), 0xFE]);
        FakeDisc.Change(disc.Path, [unchecked((byte)-400), 0xFE, 0, 0], [unchecked((byte)-400), 0xFE, 200, 0]);
        FakeDisc.Change(disc.Path, [0x4B, FakeDisc.FIRST_SCREEN, 0, 0xFF], [0x4B, FakeDisc.FIRST_SCREEN, 3, 0xFF]);
        GameDisc sut = new(disc.Path);
        ScreenPicture picture = sut.ReadPicture(FakeDisc.FIRST_SCREEN);

        // Act
        ScreenConnection connection = sut.ReadConnections(sut.Screens).Last();

        // Assert
        (connection.From, connection.To).ShouldBe(((byte)2, (byte)1));
        connection.Exit!.X.ShouldBe(picture.GetPosition(200, 0).X / 256 - 0.5, 0.0001);
        connection.Entrance!.X.ShouldBe(picture.GetPosition(-300, 0).X / 256 - 0.5, 0.0001);
    }
}