using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="Names">Several when more than one item can appear on the same spot.</param>
/// <param name="LiesHere">Whether it is there now. Otherwise it can appear.</param>
public sealed record MapMarker(Item Item, string Names, double Left, double Top, bool LiesHere = false, double Opacity = 1)
{
    public string Description => LiesHere ? $"{Names} lies here" : $"{Names} can appear here";
}