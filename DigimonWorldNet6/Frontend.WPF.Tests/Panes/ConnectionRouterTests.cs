using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;
using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Panes;

[TestFixture]
public sealed class ConnectionRouterTests
{
    private static readonly Size _size = new(400, 200);

    // Next to each other, with one between the first and the last.
    private static readonly Rect _left = new(20, 60, 80, 60);
    private static readonly Rect _middle = new(160, 60, 80, 60);
    private static readonly Rect _right = new(300, 60, 80, 60);

    [Test]
    public void Connect_ShouldGiveAStraightLine_WhenTheExitsFaceEachOther()
    {
        // Arrange
        ConnectionRouter sut = Create(_left, _middle);

        // Act
        IReadOnlyList<Point> points = sut.Connect(new PlaceConnection(0, 1, new PicturePoint(0.5, 0), new PicturePoint(-0.5, 0.1)));

        // Assert
        points.Count.ShouldBe(2);
        points[0].X.ShouldBe(_left.Right);
        points[1].X.ShouldBe(_middle.Left);
        points[0].Y.ShouldBe(points[1].Y);
    }

    [Test]
    public void Connect_ShouldStartAtTheSideOfTheExit_WhenTheOtherScreenIsOnAnotherSide()
    {
        // Arrange
        Rect from = new(20, 120, 80, 60);
        Rect to = new(160, 20, 80, 60);
        ConnectionRouter sut = Create(from, to);

        // Act
        IReadOnlyList<Point> points = sut.Connect(new PlaceConnection(0, 1, new PicturePoint(0, -0.5), new PicturePoint(-0.5, 0)));

        // Assert
        points[0].ShouldBe(new Point(60, from.Top));
        points[^1].X.ShouldBe(to.Left);
    }

    [Test]
    public void Connect_ShouldGoAroundAScreen_WhenItIsInTheWay()
    {
        // Arrange
        ConnectionRouter sut = Create(_left, _middle, _right);

        // Act
        IReadOnlyList<Point> points = sut.Connect(new PlaceConnection(0, 2));

        // Assert
        points.Count.ShouldBeGreaterThan(2);

        foreach ((Point first, Point second) in points.Zip(points.Skip(1)))
        {
            (first.X == second.X || first.Y == second.Y).ShouldBeTrue();
            new Rect(first, second).IntersectsWith(_middle).ShouldBeFalse();
        }
    }

    [Test]
    public void Connect_ShouldStartBelowTheName_WhenTheExitIsAtTheBottom()
    {
        // Arrange
        Rect above = new(20, 20, 80, 40);
        Rect name = new(30, 62, 60, 14);
        ConnectionRouter sut = new([new ScreenTile(above, name), new ScreenTile(new Rect(20, 120, 80, 40), Rect.Empty)], _size);

        // Act
        IReadOnlyList<Point> points = sut.Connect(new PlaceConnection(0, 1, new PicturePoint(0, 0.5), new PicturePoint(0, -0.5)));

        // Assert
        points.ShouldBe([new Point(60, name.Bottom + 6), new Point(60, 120)]);
    }

    [Test]
    public void Connect_ShouldUseTheMiddleOfTheSide_WhenTheExitIsNearACorner()
    {
        // Arrange
        ConnectionRouter sut = Create(_left, _middle);

        // Act
        IReadOnlyList<Point> points = sut.Connect(new PlaceConnection(0, 1, new PicturePoint(0.5, 0.4), new PicturePoint(-0.5, -0.4)));

        // Assert
        points.ShouldBe([new Point(_left.Right, 90), new Point(_middle.Left, 90)]);
    }

    [Test]
    public void Connect_ShouldStartNextToTheOtherLine_WhenAScreenHasTwoOnTheSameSide()
    {
        // Arrange: the screen on the right is in the way of a line from that side.
        Rect above = new(160, 20, 80, 60);
        ConnectionRouter sut = Create(above, new Rect(160, 120, 80, 60), new Rect(300, 120, 80, 60), new Rect(260, 20, 80, 60));
        PicturePoint exit = new(0, 0.5);

        // Act
        IReadOnlyList<Point> straight = sut.Connect(new PlaceConnection(0, 1, exit, new PicturePoint(0, -0.5)));
        IReadOnlyList<Point> other = sut.Connect(new PlaceConnection(0, 2, exit, new PicturePoint(0, -0.5)));

        // Assert
        straight.ShouldBe([new Point(200, above.Bottom), new Point(200, 120)]);
        other[0].ShouldBe(new Point(230, above.Bottom));
        other[^1].ShouldBe(new Point(340, 120));
    }

    [Test]
    public void Connect_ShouldGiveNoLine_WhenAScreenIsCompletelyEnclosed()
    {
        // Arrange: the second screen is as large as the overview.
        ConnectionRouter sut = Create(_left, new Rect(_size));

        // Act & Assert
        sut.Connect(new PlaceConnection(0, 1)).ShouldBeEmpty();
        sut.Connect(new PlaceConnection(1, 0)).ShouldBeEmpty();
    }

    private static ConnectionRouter Create(params Rect[] pictures) => new(pictures.Select(picture => new ScreenTile(picture, Rect.Empty)).ToList(), _size);

    [Test]
    public void Connect_ShouldGiveNoLine_WhenThereIsNoWayBetweenTheScreens()
    {
        // Arrange: a screen from top to bottom is in between.
        ConnectionRouter sut = Create(_left, _right, new Rect(180, 0, 40, 200));

        // Act & Assert
        sut.Connect(new PlaceConnection(0, 1)).ShouldBeEmpty();
    }

    [TestCaseSource(nameof(Layouts))]
    public void Connect_ShouldGiveTheseLines(double width, double height, Rect[] pictures, PlaceConnection[] connections, string[] expected)
    {
        // Arrange
        ConnectionRouter sut = new(pictures.Select(picture => new ScreenTile(picture, Rect.Empty)).ToList(), new Size(width, height));

        // Act
        List<string> lines = connections.Select(connection => Describe(sut.Connect(connection))).ToList();

        // Assert
        lines.ShouldBe(expected);
    }

    [Test]
    public void Connect_ShouldOnlyStartBelowTheName_WhenTheLineIsNotBesideIt()
    {
        // Arrange: the name is not as wide as the picture.
        ConnectionRouter sut = new([new ScreenTile(new Rect(20, 20, 120, 80), new Rect(65, 104, 30, 14)), new ScreenTile(new Rect(200, 180, 80, 80), Rect.Empty)], new Size(400, 300));
        PlaceConnection connection = new(0, 1, _bottom, _toTheLeft);

        // Act
        string first = Describe(sut.Connect(connection));
        string second = Describe(sut.Connect(connection));

        // Assert
        first.ShouldBe("80,124 > 80,220 > 200,220");
        second.ShouldBe("110,100 > 110,190 > 200,190");
    }

    private static readonly PicturePoint _toTheRight = new(0.5, 0);
    private static readonly PicturePoint _toTheLeft = new(-0.5, 0);
    private static readonly PicturePoint _top = new(0, -0.5);
    private static readonly PicturePoint _bottom = new(0, 0.5);

    private static IEnumerable<TestCaseData> Layouts()
    {
        PlaceConnection rightToLeft = new(0, 1, _toTheRight, _toTheLeft);
        PlaceConnection down = new(0, 1, _bottom, _top);
        Rect[] diagonal = [new(20, 20, 80, 80), new(200, 180, 80, 80)];

        yield return Layout("around a screen, above and below it", 400, 200, [_left, _middle, _right], [new(0, 2), new(0, 2), new(2, 0)],
            ["60,60 > 60,52 > 340,52 > 340,60", "60,120 > 60,128 > 340,128 > 340,120", "310,60 > 310,40 > 90,40 > 90,60"]);
        yield return Layout("to a lower screen", 400, 300, diagonal, [rightToLeft, rightToLeft, rightToLeft, rightToLeft],
            ["100,60 > 240,60 > 240,180", "100,90 > 210,90 > 210,180", "60,100 > 60,220 > 200,220", "90,100 > 90,190 > 200,190"]);
        yield return Layout("to a higher screen", 400, 300, [new(20, 180, 80, 80), new(200, 20, 80, 80)], [rightToLeft, rightToLeft],
            ["100,220 > 240,220 > 240,100", "100,190 > 210,190 > 210,100"]);
        yield return Layout("the side with the shortest line", 400, 300, diagonal, [new(0, 1, new PicturePoint(0.1, 0.4), new PicturePoint(-0.4, 0.1))],
            ["60,100 > 60,220 > 200,220"]);
        yield return Layout("more in a row", 400, 200, [_left, _middle], [rightToLeft, rightToLeft, rightToLeft, rightToLeft],
            ["100,90 > 160,90", "100,110 > 160,110", "100,70 > 160,70", "100,100 > 160,100"]);
        yield return Layout("more in a column", 200, 300, [new(60, 20, 80, 60), new(60, 180, 80, 60)], [down, down, down],
            ["100,80 > 100,180", "130,80 > 130,180", "70,80 > 70,180"]);
        yield return Layout("a difference by rounding", 400, 200, [_left, new(160, 63, 80, 60)], [rightToLeft], ["100,90 > 160,90"]);
        yield return Layout("a small difference in height", 400, 200, [_left, new(160, 70, 80, 60)], [rightToLeft], ["100,90 > 152,90 > 152,100 > 160,100"]);
        yield return Layout("exits on the wrong side", 400, 200, [_left, _middle], [new(0, 1, _toTheLeft, _toTheRight)], ["100,90 > 160,90"]);
        yield return Layout("lines that cross", 400, 300, [new(20, 20, 80, 60), new(300, 20, 80, 60), new(20, 220, 80, 60), new(300, 220, 80, 60)],
            [new(0, 3, _toTheRight, _toTheLeft), new(2, 1, _toTheRight, _toTheLeft)],
            ["100,50 > 292,50 > 292,250 > 300,250", "100,250 > 280,250 > 280,50 > 300,50"]);
        yield return Layout("screens against the edge", 300, 100, [new(0, 0, 80, 100), new(220, 0, 80, 100)], [new(0, 1), new(1, 0)], ["80,50 > 220,50", "220,80 > 80,80"]);
        yield return Layout("next to another line", 400, 320, [new(20, 20, 80, 60), new(300, 20, 80, 60), new(20, 110, 80, 60), new(300, 230, 80, 60)],
            [new(0, 3, _toTheRight, _toTheLeft), new(2, 3, _toTheRight, _top), new(2, 1, _toTheRight, _bottom)],
            ["100,50 > 292,50 > 292,260 > 300,260", "100,140 > 340,140 > 340,230", "100,120 > 340,120 > 340,80"]);

        static TestCaseData Layout(string name, double width, double height, Rect[] pictures, PlaceConnection[] connections, string[] expected) =>
            new TestCaseData(width, height, pictures, connections, expected).SetName($"Connect_ShouldGiveTheseLines ({name})");
    }

    private static string Describe(IReadOnlyList<Point> points) => string.Join(" > ", points.Select(point => FormattableString.Invariant($"{point.X},{point.Y}")));
}