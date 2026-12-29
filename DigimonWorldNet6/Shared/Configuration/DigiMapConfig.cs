namespace Shared.Configuration;

public sealed class DigiMapConfig : ScreenConfig
{
    /// <summary>The image of the game disc that the screens are read from. Null until the user chooses one.</summary>
    public string? DiscPath { get; set; }

    /// <summary>The user chose the emulator instead of a file, so every connection uses the disc that is open there.</summary>
    public bool UsesDiscOfEmulator { get; set; }

    /// <summary>The Digimon that only live in the city once they are recruited, and are not yet. Without a connection it is not known who is.</summary>
    public bool ShowUnrecruitedResidents { get; set; } = true;

    /// <summary>Where the Digimon walk, and where they charge at the player.</summary>
    public bool ShowRoutes { get; set; } = true;

    /// <summary>Show the screen of the player each time they enter another one, while connected.</summary>
    public bool SyncScreen { get; set; }
}