using System;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>A distance on the map, with its direction.</summary>
public readonly record struct MapVector(double X, double Y)
{
    public double LengthSquared => X * X + Y * Y;

    public double Length => Math.Sqrt(LengthSquared);

    public static MapVector operator +(MapVector first, MapVector second) => new(first.X + second.X, first.Y + second.Y);

    public static MapVector operator *(MapVector vector, double factor) => new(vector.X * factor, vector.Y * factor);

    public static MapVector operator /(MapVector vector, double factor) => new(vector.X / factor, vector.Y / factor);

    public static double operator *(MapVector first, MapVector second) => first.X * second.X + first.Y * second.Y;

    /// <returns>The same direction, with a length of 1.</returns>
    public MapVector Normalize() => this / Length;
}