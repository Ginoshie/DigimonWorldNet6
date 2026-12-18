namespace MemoryAccess.MemoryValues.Evolution;

/// <summary>
/// What the game requires to evolve into a Digimon. A negative value means that it is not required.
/// </summary>
public readonly record struct EvolutionRequirement(
    int PrecursorId,
    int Hp,
    int Mp,
    int Offense,
    int Defense,
    int Speed,
    int Brains,
    int CareMistakes,
    bool IsCareMistakesAMaximum,
    int Weight,
    int Discipline,
    int Happiness,
    int Battles,
    bool IsBattlesAMaximum,
    int TechniqueCount);