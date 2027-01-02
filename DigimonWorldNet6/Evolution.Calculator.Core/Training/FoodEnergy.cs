using System.Collections.Generic;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>How much energy a food gives. It is the same in the US version and Vice.</summary>
public sealed record FoodEnergy(string Name, int Energy)
{
    // In the order of the item IDs, from 38 on.
    public static IReadOnlyList<FoodEnergy> All { get; } =
    [
        new("Meat", 12),
        new("Giant Meat", 24),
        new("Sirloin", 35),
        new("Supercarrot", 10),
        new("Hawk Radish", 15),
        new("Spiny Green", 9),
        new("Digimushrm", 12),
        new("Ice Mushrm", 19),
        new("Deluxmushrm", 38),
        new("Digipine", 22),
        new("Blue Apple", 30),
        new("Red Berry", 25),
        new("Gold Acorn", 40),
        new("Big Berry", 100),
        new("Sweet Nut", 20),
        new("Super Veggy", 16),
        new("Pricklypear", 33),
        new("Orange Bana", 24),
        new("Power Fruit", 20),
        new("Power Ice", 20),
        new("Speed Leaf", 20),
        new("Sage Fruit", 20),
        new("Muscle Yam", 20),
        new("Calm Berry", 20),
        new("Digianchovy", 8),
        new("Digisnapper", 12),
        new("DigiTrout", 22),
        new("Black Trout", 27),
        new("Digicatfish", 49),
        new("Digiseabass", 35),
        new("Moldy Meat", 30),
        new("Happymushrm", 15),
        new("Chain Melon", 50)
    ];

    public override string ToString() => $"{Name} (+{Energy})";
}