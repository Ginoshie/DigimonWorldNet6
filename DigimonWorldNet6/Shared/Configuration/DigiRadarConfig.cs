namespace Shared.Configuration;

public sealed class DigiRadarConfig : ScreenConfig
{

    /// <summary>Where the Digimon charge at the player.</summary>
    public bool ShowChargeAreas { get; set; } = true;

    /// <summary>Version 1.8.0 saved one choice for all names on the map. Without a getter it is only read from an old file, and never saved again.</summary>
    public bool ShowNames
    {
        set => ShowItemLabels = ShowRecruitLabels = ShowResidentLabels = ShowEnemyLabels = value;
    }
}