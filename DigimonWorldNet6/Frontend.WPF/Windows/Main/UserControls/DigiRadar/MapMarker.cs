using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="Names">Several when more than one item can appear on the same spot.</param>
public sealed record MapMarker(Item Item, string Names, double Left, double Top);