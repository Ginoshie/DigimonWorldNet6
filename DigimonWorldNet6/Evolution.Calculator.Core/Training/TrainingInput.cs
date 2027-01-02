using System.Collections.Generic;
using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>Everything that decides how much a training gives.</summary>
/// <param name="KabuterimonIsRecruited">Improves HP, defense and speed.</param>
/// <param name="KuwagamonIsRecruited">Improves MP, offense and brains.</param>
/// <param name="UpgradedStations">Where a Fresh or In-Training trained 10 times.</param>
public sealed record TrainingInput(
    TrainingProfile Profile,
    EvolutionStage Stage,
    bool KabuterimonIsRecruited,
    bool KuwagamonIsRecruited,
    IReadOnlySet<TrainingStation> UpgradedStations,
    bool HasTrainingManual,
    FoodBoost Food,
    int Tiredness,
    bool IsVice);