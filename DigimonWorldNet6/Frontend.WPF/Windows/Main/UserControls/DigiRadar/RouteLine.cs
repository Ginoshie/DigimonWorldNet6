using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>The line on the map for the route of a Digimon.</summary>
public static class RouteLine
{
    // The lines are 5 wide with their dark edges, so there is a small space between them.
    private const double LINE_DISTANCE = 8;
    // Closer than this, the icon of the Digimon is already on its line.
    private const double CLOSE_TO_LINE = 8;
    // A sharp corner would put the line far away from the route.
    private const double SMALLEST_CORNER = 0.5;

    /// <param name="place">Where the Digimon appears.</param>
    /// <param name="route">The points of the route. The same list for every Digimon that walks it.</param>
    /// <param name="first">The point that this Digimon walks to first.</param>
    /// <param name="sharers">How many Digimon walk this route. Each has its own line, next to the others.</param>
    /// <param name="sharer">Which one of them this is, starting at 0.</param>
    public static IReadOnlyList<Point> Create(Point place, IReadOnlyList<Point> route, int first, int sharers, int sharer)
    {
        IReadOnlyList<Point> moved = Move(route, (sharer - (sharers - 1) / 2.0) * LINE_DISTANCE);
        List<Point> line = Enumerable.Range(first, route.Count + 1).Select(index => moved[index % route.Count]).ToList();

        // The Digimon first walks to its route, and then stays on it.
        return line.Zip(line.Skip(1)).Any(part => GetDistance(place, part.First, part.Second) <= CLOSE_TO_LINE) ? line : [place, .. line];
    }

    /// <summary>Moves the whole line to its side.</summary>
    private static IReadOnlyList<Point> Move(IReadOnlyList<Point> route, double distance)
    {
        List<Point> loop = [.. route, route[0]];

        // Along the same way back, the other side would be the place of the other line.
        bool isSameWayBack = loop.SequenceEqual(loop.AsEnumerable().Reverse());
        int last = isSameWayBack ? route.Count / 2 : route.Count - 1;

        return Enumerable.Range(0, route.Count).Select(index => MovePoint(index <= last ? index : route.Count - index)).ToList();

        Point MovePoint(int index)
        {
            Vector before = GetSide(index > 0 ? index - 1 : isSameWayBack ? 0 : last);
            Vector after = GetSide(isSameWayBack && index == last ? index - 1 : index);
            Vector middle = before + after;

            if (middle.Length < SMALLEST_CORNER)
            {
                middle = after;
            }

            middle.Normalize();

            return route[index] + middle * (distance / Math.Max(SMALLEST_CORNER, middle * after));
        }

        // Of the part that starts at this point.
        Vector GetSide(int index)
        {
            Vector direction = loop[index + 1] - loop[index];
            direction.Normalize();

            return new Vector(-direction.Y, direction.X);
        }
    }

    private static double GetDistance(Point point, Point start, Point end)
    {
        Vector part = end - start;
        double along = part.LengthSquared == 0 ? 0 : Math.Clamp((point - start) * part / part.LengthSquared, 0, 1);

        return (point - (start + part * along)).Length;
    }
}