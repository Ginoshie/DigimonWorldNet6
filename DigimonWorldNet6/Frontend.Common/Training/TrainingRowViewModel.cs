using System;
using System.Collections.Generic;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Common.Training;

/// <summary>One training of the Green Gym, with what it gives.</summary>
/// <param name="isUpgradedChanged">Called when the user ticks the box.</param>
/// <param name="clicked">Called when the user clicks the name or a gain.</param>
/// <param name="goalChanged">Called when the stat or its goal changes.</param>
public sealed class TrainingRowViewModel(TrainingStation station, string name, string icon, Action<TrainingRowViewModel> isUpgradedChanged, Action<TrainingRowViewModel> clicked, Action goalChanged) : BaseViewModel
{
    /// <summary>A row for every training, in the order of the stats.</summary>
    public static IReadOnlyList<TrainingRowViewModel> CreateAll(Action<TrainingRowViewModel> isUpgradedChanged, Action<TrainingRowViewModel> clicked, Action goalChanged) =>
    [
        new TrainingRowViewModel(TrainingStation.Hp, StatLabel.HP, "/Images/Icons/Stats/hp-icon.png", isUpgradedChanged, clicked, goalChanged),
        new TrainingRowViewModel(TrainingStation.Mp, StatLabel.MP, "/Images/Icons/Stats/mp-icon.png", isUpgradedChanged, clicked, goalChanged),
        new TrainingRowViewModel(TrainingStation.Offense, TrainingText.OFFENSE, "/Images/Icons/Stats/Off-icon.png", isUpgradedChanged, clicked, goalChanged),
        new TrainingRowViewModel(TrainingStation.Defense, TrainingText.DEFENSE, "/Images/Icons/Stats/Def-icon.png", isUpgradedChanged, clicked, goalChanged),
        new TrainingRowViewModel(TrainingStation.Speed, StatLabel.SPEED, "/Images/Icons/Stats/SPEED-icon.png", isUpgradedChanged, clicked, goalChanged),
        new TrainingRowViewModel(TrainingStation.Brains, StatLabel.BRAINS, "/Images/Icons/Stats/BRAINS-icon.png", isUpgradedChanged, clicked, goalChanged)
    ];

    public TrainingStation Station { get; } = station;

    public string Name { get; } = name;

    /// <summary>The icon of the stat, which is also on the sign of this training in the gym.</summary>
    public string Icon { get; } = icon;

    public ICommand ClickCommand => field ??= new CommandHandler(() => clicked(this));

    /// <summary>The Digimon gets more from this training than from others.</summary>
    public bool IsGood { get; private set => SetField(ref field, value); }

    public bool IsBad { get; private set => SetField(ref field, value); }

    /// <summary>How much more or less the Digimon gets because of its type.</summary>
    public string Talent { get; private set => SetField(ref field, value); } = string.Empty;

    /// <summary>The same, as Kabuterimon says it. Only for a training that is good or bad.</summary>
    public string NarratorText { get; private set; } = string.Empty;

    /// <summary>What it gives for the stat it is for.</summary>
    public string Gain { get; private set => SetField(ref field, value); } = string.Empty;

    /// <summary>What it also gives for another stat.</summary>
    public string Extra { get; private set => SetField(ref field, value); } = string.Empty;

    /// <summary>The highest number this stat can have.</summary>
    public int Maximum { get; } = (int)(station is TrainingStation.Hp or TrainingStation.Mp ? CheatSheetInputInfo.HP_MAX : CheatSheetInputInfo.OFFENSE_MAX);

    /// <summary>The stat of the Digimon now.</summary>
    public int Current { get; set => SetGoal(ref field, value, nameof(Current)); }

    /// <summary>What the user wants the stat to be. 0 when it does not matter.</summary>
    public int Goal { get; set => SetGoal(ref field, value, nameof(Goal)); }

    /// <summary>How many of these trainings are needed for all goals together.</summary>
    public int Trainings { get; set => SetField(ref field, value); }

    public string Tiredness { get; private set => SetField(ref field, value); } = string.Empty;

    /// <summary>How many of the trainings for the upgrade a Fresh or In-Training did. Without a connection it is all or nothing.</summary>
    public string UpgradeProgress { get; private set => SetField(ref field, value); } = FormatProgress(0);

    public bool IsUpgraded
    {
        get;
        set
        {
            if (SetField(ref field, value))
            {
                ShowProgress(value ? TrainingCalculator.TRAININGS_FOR_UPGRADE : 0);
                isUpgradedChanged(this);
            }
        }
    }

    public void ShowProgress(int trainings) => UpgradeProgress = FormatProgress(Math.Min(trainings, TrainingCalculator.TRAININGS_FOR_UPGRADE));

    public void Show(TrainingResult result)
    {
        Gain = $"+{result.Gains.Get(Station)}";
        Extra = Station switch
        {
            TrainingStation.Hp => $"+{result.Gains.Offense} Off",
            TrainingStation.Mp => $"+{result.Gains.Defense} Def",
            TrainingStation.Offense => $"+{result.Gains.Speed} Speed",
            TrainingStation.Defense => $"+{result.Gains.Brains} Brains",
            TrainingStation.Speed => $"+{result.Gains.Hp} HP",
            _ => $"+{result.Gains.Mp} MP"
        };
        IsGood = result.Talent > 0;
        IsBad = result.Talent < 0;
        Talent = TrainingText.GetTalent(Name, result.Talent);
        NarratorText = KabuterimonTrainingNarratorText.GetTalent(Name, result.Talent);
        Tiredness = $"+{result.Tiredness}";
    }

    private static string FormatProgress(int trainings) => $"{trainings}/{TrainingCalculator.TRAININGS_FOR_UPGRADE}";

    // Also tells the view when nothing changed, so a number that is too high is replaced there.
    private void SetGoal(ref int field, int value, string name)
    {
        field = Math.Clamp(value, 0, Maximum);
        OnPropertyChanged(name);
        goalChanged();
    }
}