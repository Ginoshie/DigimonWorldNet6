namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>An area on the map.</summary>
public readonly record struct MapRect(double X, double Y, double Width, double Height)
{
    public double Left => X;

    public double Top => Y;

    public double Right => X + Width;

    public double Bottom => Y + Height;
}