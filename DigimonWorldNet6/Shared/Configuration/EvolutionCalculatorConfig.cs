using Shared.Enums;

namespace Shared.Configuration;

public class EvolutionCalculatorConfig
{
    public GameVariant GameVariant { get; set; } = GameVariant.Original;

    /// <summary>When on, the version of the connected game replaces <see cref="GameVariant"/>.</summary>
    public bool AutoDetectGameVariant { get; set; } = true;
}