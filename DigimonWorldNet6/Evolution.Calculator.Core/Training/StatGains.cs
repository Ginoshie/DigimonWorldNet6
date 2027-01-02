using System;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

public sealed record StatGains(int Hp = 0, int Mp = 0, int Offense = 0, int Defense = 0, int Speed = 0, int Brains = 0)
{
    /// <returns>The gain of the stat that this station is for.</returns>
    public int Get(TrainingStation station) => station switch
    {
        TrainingStation.Hp => Hp,
        TrainingStation.Mp => Mp,
        TrainingStation.Offense => Offense,
        TrainingStation.Defense => Defense,
        TrainingStation.Speed => Speed,
        TrainingStation.Brains => Brains,
        _ => throw new ArgumentOutOfRangeException(nameof(station), station, null)
    };
}