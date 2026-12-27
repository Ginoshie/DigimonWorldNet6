namespace Shared.Configuration;

public sealed class DigiRadarConfig
{
    public bool ShowPlayer { get; set; } = true;

    public bool ShowItems { get; set; } = true;

    public bool ShowRecruits { get; set; } = true;

    /// <summary>On the map also the friendly Digimon outside the city.</summary>
    public bool ShowResidents { get; set; } = true;

    public bool ShowEnemies { get; set; } = true;

    /// <summary>The names of the Digimon on the map. The lists always have them.</summary>
    public bool ShowNames { get; set; } = true;

    /// <summary>The chance that something appears. The chance to learn a move belongs to <see cref="ShowLearnableMoves"/>.</summary>
    public bool ShowPercentages { get; set; } = true;

    /// <summary>Also the moves that are already learned.</summary>
    public bool ShowLearnableMoves { get; set; } = true;

    public bool ShowUnlearnableMoves { get; set; } = true;
}