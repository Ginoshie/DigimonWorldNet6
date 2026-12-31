using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class ScreenFileTests
{
    private const int SETUP = 12;
    private const int DOORS = SETUP + 38 * 4 + 35 * 4;
    private const int DIGIMON = DOORS + 122;
    private const int ENTRY_SIZE = 84;

    [TestCase(5, 7, 35)]
    [TestCase(2, 3, 6)]
    [TestCase(1, 1, 1)]
    [TestCase(6, 6, 0)]
    [TestCase(0, 3, 0)]
    [TestCase(-1, 3, 0)]
    public void ReadParts_ShouldGiveEveryPart_UnlessTheSizeIsImpossible(int columns, int rows, int expected)
    {
        // Arrange
        byte[] file = Create();
        WriteInts(file, SETUP + 36 * 4, [columns, rows, .. Enumerable.Range(0, 35).Select(part => 100 + part)]);
        WriteInts(file, SETUP + 27 * 4, 1234);

        // Act
        ScreenFile sut = new(file);

        // Assert
        sut.ReadParts().ShouldBe(Enumerable.Range(100, expected));
        (sut.Columns, sut.Rows, sut.CameraDistance).ShouldBe((columns, rows, 1234));
    }

    [Test]
    public void CreateCamera_ShouldLookFromTheEyeToTheTarget_AndStayLevel()
    {
        // Arrange
        byte[] file = Create();
        WriteInts(file, SETUP, 300, -1500, 700, 100, -200, 1800);

        // Act
        byte[] camera = new ScreenFile(file).CreateCamera();

        // Assert
        camera.Length.ShouldBe(32);
        double[][] rotation = Enumerable.Range(0, 3).Select(row => Enumerable.Range(0, 3).Select(column => BitConverter.ToInt16(camera, (row * 3 + column) * 2) / 4096d).ToArray()).ToArray();
        double length = Math.Sqrt(200 * 200 + 1300 * 1300 + 1100 * 1100);
        ShouldBeClose(rotation[2], [-200 / length, 1300 / length, 1100 / length]);
        rotation[0][1].ShouldBe(0);

        // The three sides have a length of 1, and stand upright on each other.
        for (int row = 0; row < 3; row++)
        {
            Multiply(rotation[row], rotation[row]).ShouldBe(1, 0.001);
            Multiply(rotation[row], rotation[(row + 1) % 3]).ShouldBe(0, 0.001);
        }

        // Down is really down, and the right side is on the right.
        rotation[1][1].ShouldBeGreaterThan(0);
        rotation[0][0].ShouldBeGreaterThan(0);

        // In the eyes of the camera it is at zero itself, at twice the scale.
        for (int row = 0; row < 3; row++)
        {
            ((double)BitConverter.ToInt32(camera, 20 + row * 4)).ShouldBe(-2 * Multiply(rotation[row], [300, -1500, 700]), 2);
        }

        static double Multiply(double[] first, double[] second) => first.Zip(second, (a, b) => a * b).Sum();

        static void ShouldBeClose(double[] actual, double[] expected) => actual.ShouldBe(expected, 0.001);
    }

    [Test]
    public void ReadDoors_ShouldReadEveryDoor_AndNoScreenBehindABrokenOne()
    {
        // Arrange: X, Z, the screen and the door behind it.
        byte[] file = Create();
        (short X, short Z, short Screen, short Target)[] doors = [(10, 20, 5, 0), (11, 21, 0, 9), (12, 22, 6, 10), (13, 23, -1, 3), (14, 24, 7, -1), (15, 25, 8, 4), (16, 26, 9, 5), (17, 27, 10, 6), (18, 28, 11, 7), (19, 29, 12, 8)];

        foreach ((int index, (short x, short z, short screen, short target)) in doors.Index())
        {
            WriteShorts(file, DOORS + index * 2, x);
            WriteShorts(file, DOORS + 40 + index * 2, z);
            WriteShorts(file, DOORS + 80 + index * 2, screen);
            WriteShorts(file, DOORS + 100 + index * 2, target);
        }

        // Act
        IReadOnlyList<ScreenDoor> result = new ScreenFile(file).ReadDoors();

        // Assert
        result.ShouldBe([new ScreenDoor(10, 20, 5, 0), new ScreenDoor(11, 21, 0, 9), new ScreenDoor(12, 22, null, 10), new ScreenDoor(13, 23, null, 3), new ScreenDoor(14, 24, null, -1),
            new ScreenDoor(15, 25, 8, 4), new ScreenDoor(16, 26, 9, 5), new ScreenDoor(17, 27, 10, 6), new ScreenDoor(18, 28, 11, 7), new ScreenDoor(19, 29, 12, 8)]);
    }

    [Test]
    public void ReadDigimon_ShouldGiveEverythingOfEachOne_WhenTheyHaveDifferentRoutes()
    {
        // Arrange
        byte[] file = Create(
            CreateDigimon(70, 3, -300, 400, 250, [1, 2, 3, 4], (1, 0, 0), (0, 9999, 9999), (2, 60, 100)),
            CreateDigimon(3, 1, 7, 8, 0, [46, 255, 255, 255]));

        // Act
        List<DigimonPlace> result = new ScreenFile(file).ReadDigimon();

        // Assert
        result.Count.ShouldBe(2);
        (result[0].Digimon, result[0].X, result[0].Z, result[0].CircleRange).ShouldBe(((short)70, -300, 400, 0));
        result[0].Route.ShouldBe([(0, 0), (60, 100)]);
        result[0].Moves.ShouldBe(new byte[] { 1, 2, 3, 4 });
        result[0].ChargeArea.ShouldBe(new ChargeArea(-300, 400, 250));
        (result[1].Digimon, result[1].X, result[1].Z).ShouldBe(((short)3, 7, 8));
        result[1].Route.ShouldBeEmpty();
        result[1].Moves.ShouldBe(new byte[] { 46, 255, 255, 255 });
    }

    // The points are X and Z. Kinds of steps: 0 is wait, 1 is walk, 2 is run.
    [TestCase(1, new[] { 1, 500, 500, 1, 600, 500 }, 2, 0, TestName = "ReadDigimon_ShouldGiveARoute_WhenThePointsAreATileApart")]
    [TestCase(1, new[] { 1, 500, 500, 1, 500, 600 }, 2, 0, TestName = "ReadDigimon_ShouldGiveARoute_WhenThePointsAreATileApartInDepth")]
    [TestCase(1, new[] { 1, 500, 500, 1, 599, 599 }, 0, 150, TestName = "ReadDigimon_ShouldGiveACircle_WhenThePointsAreClose")]
    [TestCase(1, new[] { 1, 500, 500, 2, 510, 500 }, 0, 300, TestName = "ReadDigimon_ShouldGiveAWideCircle_WhenItRuns")]
    [TestCase(1, new[] { 1, 500, 500, 0, 0, 0, 1, 510, 500 }, 0, 0, TestName = "ReadDigimon_ShouldGiveNoCircle_WhenItWaitsInBetween")]
    [TestCase(1, new int[0], 0, 0, TestName = "ReadDigimon_ShouldGiveNoCircle_WhenItStandsStill")]
    [TestCase(6, new[] { 1, 0, 0, 1, 500, 0 }, 0, 0, TestName = "ReadDigimon_ShouldGiveNoRoute_WhenItFollowsThePlayer")]
    [TestCase(6, new[] { 1, 0, 0, 1, 50, 0 }, 0, 0, TestName = "ReadDigimon_ShouldGiveNoCircle_WhenItFollowsThePlayer")]
    public void ReadDigimon_ShouldGiveTheMovement(int behavior, int[] steps, int points, int circleRange)
    {
        // Arrange
        byte[] file = Create(CreateDigimon(70, (short)behavior, 0, 0, 100, [1, 2, 3, 4], steps.Chunk(3).Select(step => ((short)step[0], (short)step[1], (short)step[2])).ToArray()));

        // Act
        DigimonPlace result = new ScreenFile(file).ReadDigimon().ShouldHaveSingleItem();

        // Assert
        (result.Route.Count, result.CircleRange).ShouldBe((points, circleRange));
    }

    [Test]
    public void ReadDigimon_ShouldStopAtTheEndOfTheSection_WhenTheirNumberIsWrong()
    {
        // Arrange
        byte[] file = Create(CreateDigimon(70, 1, 0, 0, 0, [1, 2, 3, 4]));
        WriteShorts(file, DOORS + 120, 50);

        // Act & Assert
        new ScreenFile(file).ReadDigimon().ShouldHaveSingleItem();

        // Without room for the last bytes it is not there at all.
        WriteInts(file, 8, DIGIMON + ENTRY_SIZE - 1);
        new ScreenFile(file).ReadDigimon().ShouldBeEmpty();

        WriteShorts(file, DOORS + 120, 0);
        WriteInts(file, 8, DIGIMON + ENTRY_SIZE);
        new ScreenFile(file).ReadDigimon().ShouldBeEmpty();
    }

    private static byte[] Create(params byte[][] digimon)
    {
        // Something comes after the last Digimon.
        byte[] file = [.. new byte[DIGIMON], .. digimon.SelectMany(entry => entry), .. new byte[200]];
        WriteInts(file, 0, SETUP, DOORS, file.Length - 200);
        WriteShorts(file, DOORS + 120, (short)digimon.Length);

        return file;
    }

    private static byte[] CreateDigimon(short digimon, short behavior, short x, short z, short range, short[] moves, params (short Kind, short X, short Z)[] steps)
    {
        byte[] entry = new byte[ENTRY_SIZE + steps.Length * 6];
        WriteShorts(entry, 0, digimon, behavior, x, 0, z);
        WriteShorts(entry, 16, range);
        WriteShorts(entry, 44, moves);
        WriteShorts(entry, 66, (short)steps.Length);

        foreach ((int index, (short kind, short stepX, short stepZ)) in steps.Index())
        {
            WriteShorts(entry, 68 + index * 2, kind);
            WriteShorts(entry, ENTRY_SIZE + index * 6, stepX, 0, stepZ);
        }

        return entry;
    }

    private static void WriteInts(byte[] file, int position, params int[] values) => values.SelectMany(BitConverter.GetBytes).ToArray().CopyTo(file, position);

    private static void WriteShorts(byte[] file, int position, params short[] values) => values.SelectMany(BitConverter.GetBytes).ToArray().CopyTo(file, position);
}