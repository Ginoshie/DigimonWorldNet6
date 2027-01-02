namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <param name="Type">0 is equally good at everything, 1 is better at offense and speed, 2 at MP and brains, 3 at HP and defense, and 4 is bad at everything.</param>
/// <param name="EnergyUsage">What it uses every hour.</param>
public sealed record TrainingProfile(int Type, int EnergyCapacity, int EnergyUsage);