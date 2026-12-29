namespace MemoryAccess.Disc;

/// <summary>A way from one screen to another.</summary>
/// <param name="Exit">Where the player leaves the first screen. Null when it is not known.</param>
/// <param name="Entrance">Where the player enters the other screen.</param>
public sealed record ScreenConnection(byte From, byte To, PicturePoint? Exit, PicturePoint? Entrance)
{
    /// <summary>The side of the picture on which the other screen is, by both sides: negative is left. 0 for both when it is not known.</summary>
    public double X => (Exit?.X ?? 0) - (Entrance?.X ?? 0);

    /// <summary>Negative is up.</summary>
    public double Y => (Exit?.Y ?? 0) - (Entrance?.Y ?? 0);
}