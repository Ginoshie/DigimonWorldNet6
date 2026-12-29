using System.Collections.Generic;
using System.Linq;
using MemoryAccess.Disc;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>A screen with all its versions, which look almost the same.</summary>
public sealed class PlaceOption
{
    /// <param name="name">Its own name in the game, or its number in the area.</param>
    public PlaceOption(string name, IReadOnlyList<DiscScreen> screens, GameDisc disc, (int Column, int Row) position)
    {
        Column = position.Column;
        Row = position.Row;
        Name = name;
        Versions = screens.Select((screen, index) => (screen.Id, Version: screens.Count == 1 ? string.Empty : ((char)('A' + index)).ToString()))
            .Select(screen => new ScreenOption(screen.Id, GetVersionName(screen.Version), screen.Version, disc))
            .ToList();
    }

    public string Name { get; }

    /// <summary>Where it is on the overview of the area.</summary>
    public int Column { get; }

    public int Row { get; }

    public IReadOnlyList<ScreenOption> Versions { get; }

    /// <summary>Empty when there is only one.</summary>
    public string VersionCount => Versions.Count == 1 ? string.Empty : $"{Versions.Count} variants";

    public override string ToString() => Name;

    private string GetVersionName(string version) => version.Length > 0 && !char.IsDigit(Name[^1]) ? $"{Name} {version}" : Name + version;
}