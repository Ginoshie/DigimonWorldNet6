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

    private static ConnectionRouter Create(
params Rect[] pictures) => new(pictures.Select(picture => new ScreenTile(picture, Rect.Empty)).ToList(), _size);
}