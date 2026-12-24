using System.Text.Json.Serialization;
using DigimonWorld.Evolution.Calculator.Core;
using Shared.Enums;

namespace DigimonWorld.Frontend.Web.Services;

/// <summary>What the user filled in. Saved in the browser.</summary>
public sealed class TamerData
{
    public GameVariant GameVariant { get; set; } = GameVariant.Original;

    public DigimonName Digimon { get; set; } = DigimonName.Agumon;

    public int Hp { get; set; }

    public int Mp { get; set; }

    public int Off { get; set; }

    public int Def { get; set; }

    public int Speed { get; set; }

    public int Brains { get; set; }

    public int CareMistakes { get; set; }

    public int Weight { get; set; }

    public int Happiness { get; set; }

    public int Discipline { get; set; }

    public int Battles { get; set; }

    public int Techniques { get; set; }

    public List<DigimonName> HistoricEvolutions { get; set; } = [];

    public EvolutionCalculationInput ToInput() =>
        new(Digimon, Hp, Mp, Off, Def, Speed, Brains, CareMistakes, Weight, Happiness, Discipline, Battles, Techniques);
}

/// <summary>Generated at build time, because trimming removes what reflection would need.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(TamerData))]
public sealed partial class TamerDataJsonContext : JsonSerializerContext;