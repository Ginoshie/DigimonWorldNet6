using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="Name">The name, with the number in front of it when the item is on the screen right now.</param>
/// <param name="Chance">The chance that it appears. Empty when the game does not place it here.</param>
/// <param name="IsHere">Whether it is on the screen right now.</param>
public sealed record ItemRow(Item Item, string Name, string Chance, bool IsHere);