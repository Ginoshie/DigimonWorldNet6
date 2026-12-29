namespace MemoryAccess.Disc;

/// <summary>A place on the picture of a screen, as the distance to the middle in parts of its size: -0.5 is the left or upper side.</summary>
public sealed record PicturePoint(double X, double Y);