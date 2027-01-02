using System.Text.Json.Serialization;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.Training;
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

    /// <summary>The stats the user wants to reach by training. 0 when it does not matter.</summary>
    public int GoalHp { get; set; }

    public int GoalMp { get; set; }

    public int GoalOff { get; set; }

    public int GoalDef { get; set; }

    public int GoalSpeed { get; set; }

    public int GoalBrains { get; set; }

    public bool KabuterimonIsRecruited { get; set; }

    public bool KuwagamonIsRecruited { get; set; }

    public bool HasTrainingManual { get; set; }

    public List<TrainingStation> UpgradedStations { get; set; } = [];

    /// <summary>The numbers of the moves, also of those that only other Digimon can have.</summary>
    public List<byte> KnownMoves { get; set; } = [];

    /// <summary>The name of the food that makes trainings better.</summary>
    public string? Food { get; set; }

    /// <summary>The name of the food the user gives for the energy of the trainings.</summary>
    public string? EnergyFood { get; set; }

    public EvolutionCalculationInput ToInput() =>
        new(Digimon, Hp, Mp, Off, Def, Speed, Brains, CareMistakes, Weight, Happiness, Discipline, Battles, Techniques);
}

/// <summary>Generated at build time, because trimming removes what reflection would need.</summary>
[JsonSourceGenerationOptions(UseStringEnumConverter = true)]
[JsonSerializable(typeof(TamerData))]
public sealed partial class TamerDataJsonContext : JsonSerializerContext;