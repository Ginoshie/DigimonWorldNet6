using System;
using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>
/// How much one training in the Green Gym gives, without the Bonus Try.
/// </summary>
/// <remarks>
/// Every step rounds down, like the game does. Vice has other rules in two places: brains has its own upgrade instead of the one of MP, and trainings cost extra from another tiredness on.
/// </remarks>
public static class TrainingCalculator
{
    /// <summary>A station is upgraded after this many trainings by a Fresh or In-Training.</summary>
    public const int TRAININGS_FOR_UPGRADE = 10;

    public const int MAXIMUM_TIREDNESS = 100;

    /// <summary>What a training costs on top of what the Digimon uses every hour.</summary>
    public const int EXTRA_ENERGY = 1;

    private const int PENALTY_TIREDNESS = 70;
    private const int PENALTY_TIREDNESS_VICE = 80;

    // For every training type: HP and defense, MP and brains, offense and speed.
    private static readonly int[][] _typeMultipliers = [[10, 10, 10], [10, 9, 11], [9, 11, 10], [11, 10, 9], [8, 8, 8]];

    /// <returns>From this tiredness on, every training also costs 3 happiness and 3 discipline.</returns>
    public static int GetPenaltyTiredness(bool isVice) => isVice ? PENALTY_TIREDNESS_VICE : PENALTY_TIREDNESS;

    /// <returns>Whether the next training can bring the Digimon to the tiredness that costs extra. HP is the first that does.</returns>
    public static bool NextCanCostExtra(int tiredness, bool isVice) => tiredness + GetTiredness(TrainingStation.Hp) >= GetPenaltyTiredness(isVice);

    /// <returns>The station whose upgrade counts. The US game looks at the one of MP for brains, which Vice fixed.</returns>
    public static TrainingStation GetUpgradedStation(TrainingStation station, bool isVice) => station == TrainingStation.Brains && !isVice ? TrainingStation.Mp : station;

    public static TrainingResult Calculate(TrainingStation station, TrainingInput input)
    {
        int multiplier = GetMultiplier(station, input);

        return new TrainingResult(station, GetGains(station, multiplier, input), GetTypeMultiplier(station, input.Profile) * 10 - 100, GetTiredness(station));
    }

    private static StatGains GetGains(TrainingStation station, int multiplier, TrainingInput input)
    {
        return station switch
        {
            TrainingStation.Hp => new StatGains(Hp: Gain(80, StatBoosts.Hp), Offense: Gain(2, StatBoosts.Offense)),
            TrainingStation.Mp => new StatGains(Mp: Gain(80, StatBoosts.Mp), Defense: Gain(2, StatBoosts.Defense)),
            TrainingStation.Offense => new StatGains(Offense: Gain(8, StatBoosts.Offense), Speed: Gain(2, StatBoosts.Speed)),
            TrainingStation.Defense => new StatGains(Defense: Gain(8, StatBoosts.Defense), Brains: Gain(2, StatBoosts.Brains)),
            TrainingStation.Speed => new StatGains(Hp: Gain(10, StatBoosts.Hp), Speed: Gain(8, StatBoosts.Speed)),
            TrainingStation.Brains => new StatGains(Mp: Gain(10, StatBoosts.Mp), Brains: Gain(8, StatBoosts.Brains)),
            _ => throw new ArgumentOutOfRangeException(nameof(station), station, null)
        };

        int Gain(int normal, StatBoosts stat)
        {
            if (input.Tiredness >= MAXIMUM_TIREDNESS)
            {
                return 1;
            }

            return input.Food.Stats.HasFlag(stat) ? normal * multiplier * input.Food.Value / 100 : normal * multiplier / 10;
        }
    }

    public static int GetTiredness(TrainingStation station) => station switch
    {
        TrainingStation.Hp => 10,
        TrainingStation.Mp => 7,
        TrainingStation.Offense or TrainingStation.Defense => 9,
        TrainingStation.Speed => 8,
        TrainingStation.Brains => 6,
        _ => throw new ArgumentOutOfRangeException(nameof(station), station, null)
    };

    private static int GetTypeMultiplier(TrainingStation station, TrainingProfile profile)
    {
        int column = station switch
        {
            TrainingStation.Hp or TrainingStation.Defense => 0,
            TrainingStation.Mp or TrainingStation.Brains => 1,
            _ => 2
        };

        return _typeMultipliers[Math.Min(profile.Type, _typeMultipliers.Length - 1)][column];
    }

    private static int GetMultiplier(TrainingStation station, TrainingInput input)
    {
        int numerator = GetTypeMultiplier(station, input.Profile) * input.Stage switch
        {
            EvolutionStage.Fresh or EvolutionStage.InTraining => 9,
            EvolutionStage.Rookie => 10,
            EvolutionStage.Champion => 11,
            _ => 12
        };
        int denominator = 100;

        bool gymIsUpgraded = station is TrainingStation.Hp or TrainingStation.Defense or TrainingStation.Speed ? input.KabuterimonIsRecruited : input.KuwagamonIsRecruited;

        if (gymIsUpgraded)
        {
            numerator *= 6;
            denominator *= 5;
        }

        if (input.UpgradedStations.Contains(GetUpgradedStation(station, input.IsVice)))
        {
            numerator *= 6;
            denominator *= 5;
        }

        if (input.HasTrainingManual)
        {
            numerator *= 11;
            denominator *= 10;
        }

        return numerator * 10 / denominator;
    }
}