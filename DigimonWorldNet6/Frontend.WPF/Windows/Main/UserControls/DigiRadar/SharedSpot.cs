using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>A place on the map that several Digimon share, with a line to each of the icons around it.</summary>
/// <param name="icons">A line to a Digimon that is not there is half transparent, and the dot is when nobody is there.</param>
public sealed class SharedSpot(Point position, IReadOnlyList<(Point Position, bool IsGone)> icons) : IEquatable<SharedSpot>
{
    // The lines start at the edge of the dot, because a half transparent one would show them.
    private const double DOT_RADIUS = 3.5;
    // They stop just before the icons.
    private const double GAP = 3;

    private readonly IReadOnlyList<(Point Position, bool IsGone)> _icons = icons;

    public Point Position { get; } = position;

    /// <summary>All lines in one shape, so their glow is not brighter where they come close to each other.</summary>
    public Geometry Lines { get; } = CreateLines(position, icons.Where(icon => !icon.IsGone));

    public Geometry FadedLines { get; } = CreateLines(position, icons.Where(icon => icon.IsGone));

    public double DotOpacity { get; } = icons.All(icon => icon.IsGone) ? ScreenRows.NOT_HERE_OPACITY : 1;

    public bool Equals(SharedSpot? other) => other != null && Position == other.Position && _icons.SequenceEqual(other._icons);

    public override bool Equals(object? obj) => Equals(obj as SharedSpot);

    public override int GetHashCode() => Position.GetHashCode();

    private static StreamGeometry CreateLines(Point position, IEnumerable<(Point Position, bool IsGone)> icons)
    {
        StreamGeometry lines = new();

        using (StreamGeometryContext context = lines.Open())
        {
            foreach ((Point icon, _) in icons)
            {
                Vector line = icon - position;
                double end = line.Length - ScreenRows.DIGIMON_ICON_SIZE / 2 - GAP;

                if (end > DOT_RADIUS)
                {
                    line.Normalize();
                    context.BeginFigure(position + line * DOT_RADIUS, false, false);
                    context.LineTo(position + line * end, true, false);
                }
            }
        }

        lines.Freeze();

        return lines;
    }
}