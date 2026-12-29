namespace Shared.Configuration;

/// <summary>What a page about a screen of the game shows. The Digi-Radar and the Digi-Map each have their own.</summary>
public abstract class ScreenConfig
{
    /// <summary>On the Digi-Map only on the screen the player is on.</summary>
    public bool ShowPlayer { get; set; } = true;

    public bool ShowItems { get; set; } = true;

    public bool ShowRecruits { get; set; } = true;

    /// <summary>On the map also the friendly Digimon outside the city.</summary>
    public bool ShowResidents { get; set; } = true;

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
}