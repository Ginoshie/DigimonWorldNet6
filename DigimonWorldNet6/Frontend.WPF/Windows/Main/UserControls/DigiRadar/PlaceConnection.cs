using MemoryAccess.Disc;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>Two screens that are connected, by their place in the list, and where the exit is on both pictures. Null when that is not known.</summary>
public sealed record PlaceConnection(int From, int To, PicturePoint? FromExit = null, PicturePoint? ToExit = null);