using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>Keeps the icons of Digimon that stand still apart. The ones on exactly the same spot go in a circle around it, for example everyone who can be the cook of the restaurant.</summary>
public static class SharedSpots
{
    // Two icons next to a spot, with the marker of the spot in between.
    private const double SMALLEST_RADIUS = 32;
    // From three icons on, so they do not touch each other.
    private const double RADIUS_PER_ICON = 10.5;
    // For an icon with a label next to it.
    private const double ENOUGH_ROOM = 75;
    private const int ANGLES = 12;
    private const int MAXIMUM_ATTEMPTS = 20;

    /// <param name="icons">The middle of every icon, and whether the Digimon is not there.</param>
    /// <returns>The new middle of every icon, and the spots that need a marker because their icons are around them.</returns>
    public static (List<MapPoint> Icons, List<SharedSpot> Spots) Spread(IReadOnlyList<(MapPoint Position, bool IsGone)> icons, double mapWidth, double mapHeight)
    {
        List<MapPoint> spread = [.. icons.Select(icon => icon.Position)];
        List<(MapPoint Position, List<int> Icons)> spots = [];

        foreach (List<int> group in Enumerable.Range(0, icons.Count).GroupBy(index => (Math.Round(icons[index].Position.X), Math.Round(icons[index].Position.Y))).Select(group => group.ToList()).Where(group => group.Count > 1))
        {
            MapPoint spot = icons[group[0]].Position;
            spots.Add((spot, group));

            List<MapPoint> others = Enumerable.Range(0, icons.Count).Except(group).Select(index => spread[index]).ToList();
            double radius = Math.Max(SMALLEST_RADIUS, RADIUS_PER_ICON * group.Count);

            // The whole circle moves when it does not fit, so its icons stay apart.
            MapPoint middle = new(KeepOnMap(spot.X, radius, mapWidth), KeepOnMap(spot.Y, group.Count > 2 ? radius : 0, mapHeight));

            // The circle is turned to where it stays the furthest away from the other icons. The first one is on the left when they are far enough.
            List<MapPoint> circle = Enumerable.Range(0, group.Count > 2 ? ANGLES : 1).Select(CreateCircle).MaxBy(points => Math.Min(ENOUGH_ROOM, GetDistance(points, others)))!;

            for (int index = 0; index < group.Count; index++)
            {
                spread[group[index]] = circle[index];
            }

            List<MapPoint> CreateCircle(int turn) => Enumerable.Range(0, group.Count)
                .Select(index => Math.PI + Math.Tau * (index + (double)turn / ANGLES) / group.Count)
                .Select(angle => new MapPoint(middle.X + radius * Math.Cos(angle), middle.Y + radius * Math.Sin(angle)))
                .ToList();
        }

        // Icons that only overlap a bit are pushed apart, until they touch each other.
        for (int attempt = 0; attempt < MAXIMUM_ATTEMPTS; attempt++)
        {
            bool hasMoved = false;

            for (int first = 0; first < spread.Count; first++)
            {
                for (int second = first + 1; second < spread.Count; second++)
                {
                    MapVector between = spread[second] - spread[first];
                    double overlap = ScreenRows.DIGIMON_ICON_SIZE - between.Length;

                    if (overlap < 0.5)
                    {
                        continue;
                    }

                    MapVector push = (between.Length == 0 ? new MapVector(1, 0) : between / between.Length) * overlap / 2;
                    spread[first] = KeepIconOnMap(spread[first] - push);
                    spread[second] = KeepIconOnMap(spread[second] + push);
                    hasMoved = true;
                }
            }

            if (!hasMoved)
            {
                break;
            }
        }

        return (spread, spots.Select(spot => new SharedSpot(spot.Position, spot.Icons.Select(index => (spread[index], icons[index].IsGone)).ToList())).ToList());

        static double GetDistance(List<MapPoint> circle, List<MapPoint> others) => circle.SelectMany(_ => others, (icon, other) => (icon - other).Length).DefaultIfEmpty(ENOUGH_ROOM).Min();

        MapPoint KeepIconOnMap(MapPoint icon) => new(KeepOnMap(icon.X, 0, mapWidth), KeepOnMap(icon.Y, 0, mapHeight));

        static double KeepOnMap(double position, double radius, double mapSize) => ScreenRows.KeepOnMap(position, ScreenRows.DIGIMON_ICON_SIZE + 2 * radius, mapSize);
    }
}