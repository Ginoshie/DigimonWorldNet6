namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <param name="Talent">How many percent more or less the Digimon gets because of its type.</param>
public sealed record TrainingResult(TrainingStation Station, StatGains Gains, int Talent, int Tiredness);