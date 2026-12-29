namespace MemoryAccess.Disc;

/// <summary>A place where the player leaves or enters a screen.</summary>
/// <param name="Screen">The screen behind it. Null when the script of the screen decides that.</param>
/// <param name="Door">The door of that screen in which the player comes out.</param>
public sealed record ScreenDoor(int X, int Z, int? Screen, int Door);