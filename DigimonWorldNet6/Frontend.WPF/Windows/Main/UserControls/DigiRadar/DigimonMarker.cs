using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="iconPath">Null when there is no icon of this Digimon.</param>
public sealed class DigimonMarker(MapLabel label, string? iconPath) : BaseViewModel
{
    public MapLabel Label { get; } = label;

    public string? IconPath { get; } = iconPath;

    public bool IsGone => Label.Opacity < 1;

    /// <summary>Whether its icon stays where it is. Labels are not put on it then, and make way for its label.</summary>
    public bool StandsStill { get; init; }

    public double Left
    {
        get;
        set => SetField(ref field, value);
    }

    public double Top
    {
        get;
        set => SetField(ref field, value);
    }
}