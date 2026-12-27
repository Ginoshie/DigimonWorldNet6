using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <param name="IconPath">Null when there is no icon of this Digimon.</param>
public sealed class DigimonMarker(string name, string? iconPath) : BaseViewModel
{
    public string Name { get; } = name;

    public string? IconPath { get; } = iconPath;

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

    /// <summary>Lower than right below the icon when the name of another Digimon is there.</summary>
    public double NameTop
    {
        get;
        set => SetField(ref field, value);
    }
}