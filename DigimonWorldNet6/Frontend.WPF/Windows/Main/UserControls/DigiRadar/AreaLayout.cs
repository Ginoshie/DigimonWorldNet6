using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>
/// Puts the places of an area in a grid, in the way they are connected in the game: what is behind the door on the right comes on the right.
/// </summary>
/// <remarks>
/// The screens of the game do not fit in a grid exactly, so this looks for the positions that are wrong the least:
/// it moves one place at a time as long as that makes the whole better.
/// </remarks>
public static class AreaLayout
{
    public const int MAXIMUM_COLUMNS = 8;
    public const int MAXIMUM_ROWS = 4;

    // How bad it is when a connection has the wrong direction, is longer than needed, or goes behind another place.
    private const double WRONG_DIRECTION = 3;
    private const double EXTRA_LENGTH = 1.5;
    private const double BEHIND_PLACE = 4;
    // Keeps places together that have no connection.
    private const double DISTANCE_TO_OTHERS = 0.03;

    /// <param name="count">The number of places.</param>
    /// <param name="connections">The numbers of two places, and the direction from the first to the second. The direction is 0 when it is not known.</param>
    /// <returns>The positions of the places, starting at 0.</returns>
    public static IReadOnlyList<(int Column, int Row)> Create(int count, IReadOnlyList<(int From, int To, double X, double Y)> connections)
    {
        if (count == 0)
        {
            return [];
        }

        // Another first place gives another result.
        (int Column, int Row)[] best = Enumerable.Range(0, count)
            .Select(first => Improve(CreateStart(count, first, connections), connections))
            .MinBy(positions => GetCost(positions, connections))!;
        int firstColumn = best.Min(position => position.Column);
        int firstRow = best.Min(position => position.Row);

        return best.Select(position => (position.Column - firstColumn, position.Row - firstRow)).ToList();
    }

    /// <summary>Goes from place to place, and puts each of them next to the one before it.</summary>
    private static (int Column, int Row)[] CreateStart(int count, int first, IReadOnlyList<(int From, int To, double X, double Y)> connections)
    {
        (int Column, int Row)[] positions = new (int, int)[count];
        HashSet<int> placed = [];

        foreach (int place in Enumerable.Range(0, count).Prepend(first).Where(place => !placed.Contains(place)))
        {
            Queue<int> queue = new();
            Put(place, (MAXIMUM_COLUMNS / 2, MAXIMUM_ROWS / 2));

            while (queue.TryDequeue(out int current))
            {
                foreach ((int from, int to, double x, double y) in connections)
                {
                    if (from == current && !placed.Contains(to))
                    {
                        Put(to, (positions[current].Column + ToStep(x), positions[current].Row + ToStep(y)));
                    } else if (to == current && !placed.Contains(from))
                    {
                        Put(from, (positions[current].Column - ToStep(x), positions[current].Row - ToStep(y)));
                    }
                }
            }

            void Put(int newPlace, (int Column, int Row) wanted)
            {
                positions[newPlace] = GetCells()
                    .Where(cell => placed.All(other => positions[other] != cell))
                    .MinBy(cell => Math.Pow(cell.Column - wanted.Column, 2) + Math.Pow(cell.Row - wanted.Row, 2));
                placed.Add(newPlace);
                queue.Enqueue(newPlace);
            }
        }

        return positions;

        static int ToStep(double direction) => Math.Abs(direction) < 0.3 ? 0 : Math.Sign(direction);
    }

    private static (int Column, int Row)[] Improve((int Column, int Row)[] positions, IReadOnlyList<(int From, int To, double X, double Y)> connections)
    {
        double cost = GetCost(positions, connections);
        bool isBetter = true;

        while (isBetter)
        {
            isBetter = false;

            for (int place = 0; place < positions.Length; place++)
            {
                foreach ((int Column, int Row) cell in GetCells())
                {
                    (int Column, int Row) previous = positions[place];
                    // Two places can also change places.
                    int other = Array.IndexOf(positions, cell);
                    positions[place] = cell;

                    if (other >= 0)
                    {
                        positions[other] = previous;
                    }

                    double newCost = GetCost(positions, connections);

                    if (newCost < cost - 0.0001)
                    {
                        cost = newCost;
                        isBetter = true;
                    } else
                    {
                        if (other >= 0)
                        {
                            positions[other] = cell;
                        }

                        positions[place] = previous;
                    }
                }
            }
        }

        return positions;
    }

    private static double GetCost((int Column, int Row)[] positions, IReadOnlyList<(int From, int To, double X, double Y)> connections)
    {
        double cost = 0;

        foreach ((int from, int to, double x, double y) in connections)
        {
            double columns = positions[to].Column - positions[from].Column;
            double rows = positions[to].Row - positions[from].Row;
            double length = Math.Sqrt(columns * columns + rows * rows);
            double directionLength = Math.Sqrt(x * x + y * y);

            if (directionLength > 0)
            {
                cost += WRONG_DIRECTION * (1 - (columns * x + rows * y) / (length * directionLength));
            }

            cost += EXTRA_LENGTH * (length - 1);
            cost += BEHIND_PLACE * positions.Where((_, place) => place != from && place != to).Count(position => IsBetween(position, positions[from], positions[to]));
        }

        for (int place = 0; place < positions.Length; place++)
        {
            for (int other = 0; other < place; other++)
            {
                cost += DISTANCE_TO_OTHERS * (Math.Abs(positions[place].Column - positions[other].Column) + Math.Abs(positions[place].Row - positions[other].Row));
            }
        }

        return cost;
    }

    /// <returns>Whether the line between the middles of two cells goes through this cell.</returns>
    private static bool IsBetween((int Column, int Row) cell, (int Column, int Row) from, (int Column, int Row) to)
    {
        double columns = to.Column - from.Column;
        double rows = to.Row - from.Row;
        double part = ((cell.Column - from.Column) * columns + (cell.Row - from.Row) * rows) / (columns * columns + rows * rows);

        return part is > 0 and < 1 && Math.Abs(from.Column + part * columns - cell.Column) < 0.4 && Math.Abs(from.Row + part * rows - cell.Row) < 0.4;
    }

    private static IEnumerable<(int Column, int Row)> GetCells() =>
        Enumerable.Range(0, MAXIMUM_ROWS).SelectMany(row => Enumerable.Range(0, MAXIMUM_COLUMNS).Select(column => (column, row)));
}