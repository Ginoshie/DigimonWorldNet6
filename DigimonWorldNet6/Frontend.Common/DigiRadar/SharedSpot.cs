using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>A place on the map that several Digimon share, with a line to each of the icons around it.</summary>
/// <param name="icons">A line to a Digimon that is not there is half transparent, and the dot is when nobody is there.</param>
public sealed class SharedSpot(MapPoint position, IReadOnlyList<(MapPoint Position, bool IsGone)> icons) : IEquatable<SharedSpot>
{
    // The lines start at the edge of the dot, because a half transparent one would show them.
    private const double DOT_RADIUS = 3.5;
    // They stop just before the icons.
    private const double GAP = 3;

    private readonly IReadOnlyList<(MapPoint Position, bool IsGone)> _icons = icons;

    public MapPoint Position { get; } = position;

    /// <summary>All lines in one shape, as path data, so their glow is not brighter where they come close to each other.</summary>
    public string Lines { get; } = CreateLines(position, icons.Where(icon => !icon.IsGone));

    public string FadedLines { get; } = CreateLines(position, icons.Where(icon => icon.IsGone));

    public double DotOpacity { get; } = icons.All(icon => icon.IsGone) ? ScreenRows.NOT_HERE_OPACITY : 1;

    public bool Equals(SharedSpot? other) => other != null && Position == other.Position && _icons.SequenceEqual(other._icons);

    public override bool Equals(object? obj) => Equals(obj as SharedSpot);

    public override int GetHashCode() => Position.GetHashCode();

    private static string CreateLines(MapPoint position, IEnumerable<(MapPoint Position, bool IsGone)> icons)
    {
        List<string> lines = [];

        foreach ((MapPoint icon, _) in icons)
        {
            MapVector line = icon - position;
            double end = line.Length - ScreenRows.DIGIMON_ICON_SIZE / 2 - GAP;

            if (end > DOT_RADIUS)
            {
                MapVector direction = line.Normalize();
                lines.Add($"M {position + direction * DOT_RADIUS} L {position + direction * end}");
            }
        }

        return string.Join(' ', lines);
    }
}