using System.Collections.Generic;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>The hours of the day in which the same Digimon are on a screen.</summary>
/// <param name="IsNow">Whether it is for what is on the screen of the player right now. It has no hours.</param>
public sealed record PeriodOption(string Name, IReadOnlyList<int> Hours, bool IsNow = false)
{
    public static PeriodOption CreateNow() => new("Now", new List<int>(), true);

    public override string ToString() => Name;
}