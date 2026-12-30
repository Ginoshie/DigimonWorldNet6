using DigimonWorld.Frontend.Common.DigiRadar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using MemoryAccess.Disc;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>
/// Finds the lines between the screens on the overview. A line starts at the middle of the side of the picture where the exit is, goes around the other screens,
/// and prefers to stay away from the lines before it. More lines on the same side start next to each other. For an exit near a corner or in the middle of the picture, the side with the shortest line wins.
/// </summary>
public sealed class ConnectionRouter
{
    // The distance between two points a line can go through.
    private const int STEP = 4;
    private const double DISTANCE_TO_SCREEN = 8;
    // Between a name and the start of a line below it.
    private const double DISTANCE_TO_NAME = 6;

    // How bad a corner is, and a step on or next to another line, compared to a normal step.
    private const double CORNER = 25;
    private const double ON_OTHER_LINE = 8;
    private const double NEAR_OTHER_LINE = 4;
    private const int DISTANCE_TO_OTHER_LINE = 2 * STEP;
    // How bad it is to use another side, for every pixel that it is farther from the exit.
    private const double WRONG_SIDE = 0.3;

    // Between the starts of lines on the same side. The smaller ones are for a side without room for the first.
    private static readonly int[] _distancesBetweenLines = [30, 20, 10];

    private static readonly (int X, int Y)[] _directions = [(1, 0), (0, 1), (-1, 0), (0, -1)];

    private readonly IReadOnlyList<ScreenTile> _tiles;
    private readonly int _columns;
    private readonly int _rows;
    private readonly bool[] _isBlocked;
    private readonly double[] _otherLines;
    private readonly List<(int Screen, int Side, double Offset)> _starts = [];

    public ConnectionRouter(IReadOnlyList<ScreenTile> tiles, Size size)
    {
        _tiles = tiles;
        _columns = (int)(size.Width / STEP) + 1;
        _rows = (int)(size.Height / STEP) + 1;
        _isBlocked = new bool[_columns * _rows];
        _otherLines = new double[_columns * _rows];

        foreach (Rect area in tiles.SelectMany(tile => new[] { tile.Picture, tile.Name }).Where(area => area is { IsEmpty: false, Width: > 0 }))
        {
            Rect blocked = Rect.Inflate(area, DISTANCE_TO_SCREEN - 0.5, DISTANCE_TO_SCREEN - 0.5);

            for (int row = Math.Max(0, (int)Math.Ceiling(blocked.Top / STEP)); row < _rows && row * STEP <= blocked.Bottom; row++)
            {
                for (int column = Math.Max(0, (int)Math.Ceiling(blocked.Left / STEP)); column < _columns && column * STEP <= blocked.Right; column++)
                {
                    _isBlocked[row * _columns + column] = true;
                }
            }
        }
    }

    /// <returns>The corners of the line, from the first screen to the second. Empty when there is no room for it.</returns>
    public IReadOnlyList<Point> Connect(PlaceConnection connection)
    {
        List<LineEnd> starts = GetEnds(connection.From, connection.To, connection.FromExit);
        List<LineEnd> ends = GetEnds(connection.To, connection.From, connection.ToExit);

        if (FindPath(starts, ends) is not var (start, end, path))
        {
            return [];
        }

        _starts.Add((connection.From, start.Side, start.Offset));
        _starts.Add((connection.To, end.Side, end.Offset));

        foreach (int cell in path)
        {
            AddLine(cell);
        }

        // With a step in both screens, because a line can have a corner right next to a screen.
        List<Point> cells = [GetPoint(path[0], start.Side), .. path.Select(cell => GetPoint(cell)), GetPoint(path[^1], end.Side)];
        List<Point> points = [start.Point, .. cells.Where((point, index) => index > 0 && index < cells.Count - 1 && !IsStraight(cells[index - 1], point, cells[index + 1])), end.Point];

        // Two screens on the same height can still be in different cells.
        if (points.Count == 4 && start.Side % 2 == end.Side % 2 && (Align(end.Point, start) - end.Point).Length < STEP)
        {
            points = [start.Point, end.Point];
        }

        // The middle of a side is not always on the grid of the cells.
        points[1] = Align(points[1], start);

        if (points.Count > 2)
        {
            points[^2] = Align(points[^2], end);
        }

        return points;

        Point GetPoint(int cell, int? sideBefore = null)
        {
            (int x, int y) = sideBefore is { } side ? _directions[side] : (0, 0);

            return new Point((cell % _columns - x) * STEP, (cell / _columns - y) * STEP);
        }

        static Point Align(Point corner, LineEnd end) => end.Side % 2 == 0 ? new Point(corner.X, end.Point.Y) : new Point(end.Point.X, corner.Y);
    }

    /// <returns>The sides where the line can start.</returns>
    private List<LineEnd> GetEnds(int screen, int other, PicturePoint? exit)
    {
        ScreenTile tile = _tiles[screen];
        double[] distances = exit == null
            ? [0, 0, 0, 0]
            : [(0.5 - exit.X) * tile.Picture.Width, (0.5 - exit.Y) * tile.Picture.Height, (0.5 + exit.X) * tile.Picture.Width, (0.5 + exit.Y) * tile.Picture.Height];

        return Enumerable.Range(0, _directions.Length)
            .Select(side => (Side: side, Offset: GetOffset(screen, other, side)))
            .Select(end => (end.Side, end.Offset, Start: GetStart(tile, end.Side, end.Offset)))
            .Where(end => end.Start.Cell >= 0)
            .Select(end => new LineEnd(end.Start.Point, end.Start.Cell, end.Side, end.Offset, WRONG_SIDE * (distances[end.Side] - distances.Min())))
            .ToList();
    }

    /// <returns>The distance to the middle of the side: 0 for the first line, and the later ones next to it, on the side of the other screen.</returns>
    private double GetOffset(int screen, int other, int side)
    {
        Rect picture = _tiles[screen].Picture;
        Vector difference = GetMiddle(_tiles[other].Picture) - GetMiddle(picture);
        double distance = side % 2 == 0 ? difference.Y : difference.X;
        double room = (side % 2 == 0 ? picture.Height : picture.Width) / 2 - DISTANCE_TO_SCREEN;
        // A line between two screens that are right across from each other is only straight with the same distance on both.
        bool isAcross = Math.Abs(distance) < STEP;

        return _distancesBetweenLines
            .SelectMany(step => Enumerable.Range(0, (int)(Math.Max(0, room) / step) + 1).SelectMany(index => new double[] { index * step, -index * step }))
            .Select(offset => distance < -STEP ? -offset : offset)
            .Where(offset => IsFree(screen, side, offset) && (!isAcross || IsFree(other, (side + 2) % 4, offset)))
            .FirstOrDefault();
    }

    private bool IsFree(int screen, int side, double offset) => !_starts.Contains((screen, side, offset));

    private static Point GetMiddle(Rect picture) => new(picture.Left + picture.Width / 2, picture.Top + picture.Height / 2);

    /// <returns>Where the line touches the screen, and the first cell outside of it. A line down starts below the name.</returns>
    private (Point Point, int Cell) GetStart(ScreenTile tile, int side, double offset)
    {
        Rect picture = tile.Picture;
        Point middle = GetMiddle(picture) + (side % 2 == 0 ? new Vector(0, offset) : new Vector(offset, 0));
        Point point = side switch
        {
            0 => new Point(picture.Right, middle.Y),
            1 => new Point(middle.X, middle.X > tile.Name.Left - STEP && middle.X < tile.Name.Right + STEP ? tile.Name.Bottom + DISTANCE_TO_NAME : picture.Bottom),
            2 => new Point(picture.Left, middle.Y),
            _ => new Point(middle.X, picture.Top)
        };
        (int x, int y) = _directions[side];
        int column = (int)Math.Round(point.X / STEP);
        int row = (int)Math.Round(point.Y / STEP);

        while (column >= 0 && column < _columns && row >= 0 && row < _rows)
        {
            if (!_isBlocked[row * _columns + column])
            {
                return (point, row * _columns + column);
            }

            column += x;
            row += y;
        }

        return (point, -1);
    }

    /// <returns>Null when there is no room for a line.</returns>
    private (LineEnd Start, LineEnd End, List<int> Path)? FindPath(IReadOnlyList<LineEnd> starts, IReadOnlyList<LineEnd> ends)
    {
        if (starts.Count == 0 || ends.Count == 0)
        {
            return null;
        }

        double[] costs = new double[_isBlocked.Length * 4];
        int[] previous = new int[costs.Length];
        Array.Fill(costs, double.PositiveInfinity);
        Array.Fill(previous, -1);
        PriorityQueue<int, double> queue = new();

        foreach (LineEnd start in starts)
        {
            costs[start.State] = start.Cost;
            queue.Enqueue(start.State, start.Cost + GetDistance(start.Cell));
        }

        // The best line so far. A side with a higher cost can still have a better one.
        LineEnd? best = null;
        double bestCost = double.PositiveInfinity;

        while (queue.TryDequeue(out int state, out double priority) && priority < bestCost)
        {
            int cell = state / 4;
            int direction = state % 4;

            foreach (LineEnd end in ends.Where(end => end.Cell == cell && (end.Side + 2) % 4 == direction && costs[state] + end.Cost < bestCost))
            {
                best = end;
                bestCost = costs[state] + end.Cost;
            }

            if (priority > costs[state] + GetDistance(cell) + 0.0001)
            {
                continue;
            }

            // A corner in the same place, or a step ahead.
            Add(cell, (direction + 1) % 4, CORNER);
            Add(cell, (direction + 3) % 4, CORNER);
            int column = cell % _columns + _directions[direction].X;
            int row = cell / _columns + _directions[direction].Y;

            if (column >= 0 && column < _columns && row >= 0 && row < _rows && !_isBlocked[row * _columns + column])
            {
                Add(row * _columns + column, direction, 1 + _otherLines[row * _columns + column]);
            }

            void Add(int nextCell, int nextDirection, double cost)
            {
                int next = nextCell * 4 + nextDirection;

                if (costs[state] + cost < costs[next])
                {
                    costs[next] = costs[state] + cost;
                    previous[next] = state;
                    queue.Enqueue(next, costs[next] + GetDistance(nextCell));
                }
            }
        }

        if (best == null)
        {
            return null;
        }

        List<int> path = GetPath(best.Cell * 4 + (best.Side + 2) % 4);

        return (starts.First(start => start.Cell == path[0]), best, path);

        // The shortest distance to any of the ends.
        int GetDistance(int cell) => ends.Min(end => Math.Abs(cell % _columns - end.Cell % _columns) + Math.Abs(cell / _columns - end.Cell / _columns));

        List<int> GetPath(int state)
        {
            List<int> cells = [];

            for (int current = state; current >= 0; current = previous[current])
            {
                if (cells.Count == 0 || cells[^1] != current / 4)
                {
                    cells.Add(current / 4);
                }
            }

            cells.Reverse();

            return cells;
        }
    }

    private void AddLine(int cell)
    {
        const int CELLS = DISTANCE_TO_OTHER_LINE / STEP;

        for (int row = Math.Max(0, cell / _columns - CELLS); row <= Math.Min(_rows - 1, cell / _columns + CELLS); row++)
        {
            for (int column = Math.Max(0, cell % _columns - CELLS); column <= Math.Min(_columns - 1, cell % _columns + CELLS); column++)
            {
                int near = row * _columns + column;
                _otherLines[near] = Math.Max(_otherLines[near], near == cell ? ON_OTHER_LINE : NEAR_OTHER_LINE);
            }
        }
    }

    private static bool IsStraight(Point before, Point point, Point after) =>
        Math.Abs(before.X - point.X) < 0.01 && Math.Abs(point.X - after.X) < 0.01 || Math.Abs(before.Y - point.Y) < 0.01 && Math.Abs(point.Y - after.Y) < 0.01;

    /// <param name="Point">Where the line touches the screen.</param>
    /// <param name="Cell">The first one outside the screen.</param>
    /// <param name="Offset">The distance to the middle of the side.</param>
    /// <param name="Cost">How bad it is to use this side.</param>
    private sealed record LineEnd(Point Point, int Cell, int Side, double Offset, double Cost)
    {
        public int State => Cell * 4 + Side;
    }
}