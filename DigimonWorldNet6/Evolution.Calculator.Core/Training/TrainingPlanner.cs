using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>Finds the fewest trainings that reach a goal for every stat.</summary>
/// <remarks>
/// Every training also gives a bit of a second stat, in two separate circles: HP, offense, speed and back to HP, and MP, defense, brains and back to MP.
/// </remarks>
public static class TrainingPlanner
{
    private static readonly TrainingStation[][] _circles =
    [
        [TrainingStation.Hp, TrainingStation.Offense, TrainingStation.Speed],
        [TrainingStation.Mp, TrainingStation.Defense, TrainingStation.Brains]
    ];

    /// <param name="missing">How much every stat is below its goal. A stat that is left out needs nothing.</param>
    /// <param name="input">Its tiredness does not count, because the Digimon rests in between.</param>
    public static IReadOnlyDictionary<TrainingStation, int> Plan(IReadOnlyDictionary<TrainingStation, int> missing, TrainingInput input)
    {
        TrainingInput rested = input with { Tiredness = 0 };

        return _circles.SelectMany(circle => PlanCircle(circle, missing, rested)).ToDictionary();
    }

    private static Dictionary<TrainingStation, int> PlanCircle(TrainingStation[] circle, IReadOnlyDictionary<TrainingStation, int> missing, TrainingInput input)
    {
        int[] needed = circle.Select(station => Math.Max(0, missing.GetValueOrDefault(station))).ToArray();
        StatGains[] gains = circle.Select(station => TrainingCalculator.Calculate(station, input).Gains).ToArray();
        int[] main = circle.Select((station, index) => gains[index].Get(station)).ToArray();
        int[] extra = circle.Select((_, index) => gains[index].Get(circle[(index + 1) % circle.Length])).ToArray();
        int[] best = [];

        // The first number decides the other two, so trying them all always finds the best.
        for (int first = 0; first <= DivideUp(needed[0], main[0]); first++)
        {
            int second = DivideUp(needed[1] - first * extra[0], main[1]);
            int third = DivideUp(needed[2] - second * extra[1], main[2]);

            if (first * main[0] + third * extra[2] >= needed[0] && (best.Length == 0 || first + second + third < best.Sum()))
            {
                best = [first, second, third];
            }
        }

        return circle.Zip(best).ToDictionary(pair => pair.First, pair => pair.Second);
    }

    private static int DivideUp(int value, int divisor) => value <= 0 ? 0 : (value + divisor - 1) / divisor;
}