using System;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>A place on the map.</summary>
public readonly record struct MapPoint(double X, double Y)
{
    public static MapVector operator -(MapPoint end, MapPoint start) => new(end.X - start.X, end.Y - start.Y);

    public static MapPoint operator +(MapPoint point, MapVector distance) => new(point.X + distance.X, point.Y + distance.Y);

    public static MapPoint operator -(MapPoint point, MapVector distance) => new(point.X - distance.X, point.Y - distance.Y);

    public override string ToString() => FormattableString.Invariant($"{X},{Y}");
}