namespace Shared.Configuration;

public sealed class DigiRadarConfig
{
    /// <summary>The image of the game disc that the screens are read from. Null until the user chooses one.</summary>
    public string? DiscPath { get; set; }

    /// <summary>The user chose the emulator instead of a file, so every connection uses the disc that is open there.</summary>
    public bool UsesDiscOfEmulator { get; set; }

    /// <summary>Only on the screen the player is on.</summary>
    public bool ShowPlayer { get; set; } = true;

    public bool ShowItems { get; set; } = true;

    public bool ShowRecruits { get; set; } = true;

    /// <summary>On the map also the friendly Digimon outside the city.</summary>
    public bool ShowResidents { get; set; } = true;

    /// <summary>The Digimon that only live in the city once they are recruited, and are not yet. Without a connection it is not known who is.</summary>
    public bool ShowUnrecruitedResidents { get; set; } = true;

    public bool ShowEnemies { get; set; } = true;

    /// <summary>The names on the map. The lists always have them.</summary>
    public bool ShowItemLabels { get; set; } = true;

    public bool ShowRecruitLabels { get; set; } = true;

    /// <summary>Also of the friendly Digimon outside the city.</summary>
    public bool ShowResidentLabels { get; set; } = true;

    public bool ShowEnemyLabels { get; set; } = true;

    /// <summary>The chance that something appears. The chance to learn a move belongs to <see cref="ShowLearnableMoves"/>.</summary>
    public bool ShowPercentages { get; set; } = true;

    /// <summary>Also the moves that are already learned.</summary>
    public bool ShowLearnableMoves { get; set; } = true;

    public bool ShowUnlearnableMoves { get; set; } = true;

    /// <summary>Where the Digimon walk, and where they charge at the player.</summary>
    public bool ShowRoutes { get; set; } = true;

    /// <summary>Show the screen of the player each time they enter another one, while connected.</summary>
    public bool SyncScreen { get; set; } = true;

    /// <summary>Version 1.8.0 saved one choice for all names on the map. Without a getter it is only read from an old file, and never saved again.</summary>
    public bool ShowNames
    {
        set => ShowItemLabels = ShowRecruitLabels = ShowResidentLabels = ShowEnemyLabels = value;
    }
}