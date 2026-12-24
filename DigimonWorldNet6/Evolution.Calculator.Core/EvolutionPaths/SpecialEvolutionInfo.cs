using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;

/// <summary>
/// Represents a special evolution that is available through non-standard means.
/// </summary>
public sealed class SpecialEvolutionInfo(DigimonName target, string description)
{
    public DigimonName Target { get; } = target;
    public string Name { get; } = target.ToString();
    public string Description { get; } = description;
}
