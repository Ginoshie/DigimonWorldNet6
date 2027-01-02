using System.Collections.Generic;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>Food that makes trainings better for 6 hours.</summary>
/// <param name="Value">10 is normal.</param>
public sealed record FoodBoost(string Name, StatBoosts Stats, int Value)
{
    public static FoodBoost None { get; } = new("None", StatBoosts.None, 0);

    public static IReadOnlyList<FoodBoost> All { get; } =
    [
        None,
        new("Supercarrot", StatBoosts.Offense | StatBoosts.Brains | StatBoosts.Mp, 12),
        new("Hawk Radish", StatBoosts.Defense | StatBoosts.Speed | StatBoosts.Hp, 12),
        new("Digipine", StatBoosts.Offense | StatBoosts.Defense | StatBoosts.Speed | StatBoosts.Brains | StatBoosts.Hp | StatBoosts.Mp, 15)
    ];

    public override string ToString() => Name;
}