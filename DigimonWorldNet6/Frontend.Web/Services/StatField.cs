using DigimonWorld.Frontend.Common.Constants;

namespace DigimonWorld.Frontend.Web.Services;

/// <summary>A number the user can fill in, with the limits of the desktop app.</summary>
public sealed record StatField(string Label, string Hint, int Minimum, int Maximum, Func<TamerData, int> Get, Action<TamerData, int> Set)
{
    public static readonly StatField Hp = new(StatLabel.HP, CalculatorTooltip.HP, 0, 9999, data => data.Hp, (data, value) => data.Hp = value);
    public static readonly StatField Mp = new(StatLabel.MP, CalculatorTooltip.MP, 0, 9999, data => data.Mp, (data, value) => data.Mp = value);
    public static readonly StatField Off = new(StatLabel.OFF, CalculatorTooltip.OFFENSE, 0, 999, data => data.Off, (data, value) => data.Off = value);
    public static readonly StatField Def = new(StatLabel.DEF, CalculatorTooltip.DEFENSE, 0, 999, data => data.Def, (data, value) => data.Def = value);
    public static readonly StatField Speed = new(StatLabel.SPEED, CalculatorTooltip.SPEED, 0, 999, data => data.Speed, (data, value) => data.Speed = value);
    public static readonly StatField Brains = new(StatLabel.BRAINS, CalculatorTooltip.BRAINS, 0, 999, data => data.Brains, (data, value) => data.Brains = value);
    public static readonly StatField CareMistakes = new(StatLabel.CARE_MISTAKES, CalculatorTooltip.CARE_MISTAKES, 0, 9999, data => data.CareMistakes, (data, value) => data.CareMistakes = value);
    public static readonly StatField Weight = new(StatLabel.WEIGHT, CalculatorTooltip.WEIGHT, 0, 99, data => data.Weight, (data, value) => data.Weight = value);
    public static readonly StatField Happiness = new(StatLabel.HAPPINESS, CalculatorTooltip.HAPPINESS, -100, 100, data => data.Happiness, (data, value) => data.Happiness = value);
    public static readonly StatField Discipline = new(StatLabel.DISCIPLINE, CalculatorTooltip.DISCIPLINE, 0, 100, data => data.Discipline, (data, value) => data.Discipline = value);
    public static readonly StatField Battles = new(StatLabel.BATTLES, CalculatorTooltip.BATTLES, 0, 9999, data => data.Battles, (data, value) => data.Battles = value);
    public static readonly StatField Techniques = new(StatLabel.TECHNIQUES, CalculatorTooltip.TECHNIQUES, 0, 56, data => data.Techniques, (data, value) => data.Techniques = value);

    public static readonly StatField GoalHp = new(TrainingText.GetGoalTitle(StatLabel.HP), TrainingText.GOAL_TOOLTIP, 0, 9999, data => data.GoalHp, (data, value) => data.GoalHp = value);
    public static readonly StatField GoalMp = new(TrainingText.GetGoalTitle(StatLabel.MP), TrainingText.GOAL_TOOLTIP, 0, 9999, data => data.GoalMp, (data, value) => data.GoalMp = value);
    public static readonly StatField GoalOff = new(TrainingText.GetGoalTitle(TrainingText.OFFENSE), TrainingText.GOAL_TOOLTIP, 0, 999, data => data.GoalOff, (data, value) => data.GoalOff = value);
    public static readonly StatField GoalDef = new(TrainingText.GetGoalTitle(TrainingText.DEFENSE), TrainingText.GOAL_TOOLTIP, 0, 999, data => data.GoalDef, (data, value) => data.GoalDef = value);
    public static readonly StatField GoalSpeed = new(TrainingText.GetGoalTitle(StatLabel.SPEED), TrainingText.GOAL_TOOLTIP, 0, 999, data => data.GoalSpeed, (data, value) => data.GoalSpeed = value);
    public static readonly StatField GoalBrains = new(TrainingText.GetGoalTitle(StatLabel.BRAINS), TrainingText.GOAL_TOOLTIP, 0, 999, data => data.GoalBrains, (data, value) => data.GoalBrains = value);

    public static IReadOnlyList<StatField> All { get; } = [Hp, Mp, Off, Def, Speed, Brains, CareMistakes, Weight, Happiness, Discipline, Battles, Techniques];

    /// <summary>Only for the page Training.</summary>
    public static IReadOnlyList<StatField> Training { get; } = [GoalHp, GoalMp, GoalOff, GoalDef, GoalSpeed, GoalBrains];
}