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
}