using System;
using System.Collections.Generic;
using System.Globalization;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.EvolutionCalculator;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Inputs;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed class CalculatorPageViewModel : INarratedPage, IDisposable
{
    public CalculatorPageViewModel()
    {
        List<NumberInput> inputs =
        [
            Create(StatLabel.HP, CalculatorTooltip.HP, CheatSheetInputInfo.HP_MIN, CheatSheetInputInfo.HP_MAX, () => Calculator.Hp, value => Calculator.Hp = value),
            Create(StatLabel.SPEED, CalculatorTooltip.SPEED, CheatSheetInputInfo.SPEED_MIN, CheatSheetInputInfo.SPEED_MAX, () => Calculator.Speed, value => Calculator.Speed = value),
            Create(StatLabel.HAPPINESS, CalculatorTooltip.HAPPINESS, CheatSheetInputInfo.HAPPINESS_MIN, CheatSheetInputInfo.HAPPINESS_MAX, () => Calculator.Happiness, value => Calculator.Happiness = value),
            Create(StatLabel.MP, CalculatorTooltip.MP, CheatSheetInputInfo.MP_MIN, CheatSheetInputInfo.MP_MAX, () => Calculator.Mp, value => Calculator.Mp = value),
            Create(StatLabel.BRAINS, CalculatorTooltip.BRAINS, CheatSheetInputInfo.BRAINS_MIN, CheatSheetInputInfo.BRAINS_MAX, () => Calculator.Brains, value => Calculator.Brains = value),
            Create(StatLabel.DISCIPLINE, CalculatorTooltip.DISCIPLINE, CheatSheetInputInfo.DISCIPLINE_MIN, CheatSheetInputInfo.DISCIPLINE_MAX, () => Calculator.Discipline, value => Calculator.Discipline = value),
            Create(StatLabel.OFF, CalculatorTooltip.OFFENSE, CheatSheetInputInfo.OFFENSE_MIN, CheatSheetInputInfo.OFFENSE_MAX, () => Calculator.Off, value => Calculator.Off = value),
            Create(StatLabel.WEIGHT, CalculatorTooltip.WEIGHT, CheatSheetInputInfo.WEIGHT_MIN, CheatSheetInputInfo.WEIGHT_MAX, () => Calculator.Weight, value => Calculator.Weight = value),
            Create(StatLabel.BATTLES, CalculatorTooltip.BATTLES, CheatSheetInputInfo.BATTLES_MIN, CheatSheetInputInfo.BATTLES_MAX, () => Calculator.Battles, value => Calculator.Battles = value),
            Create(StatLabel.DEF, CalculatorTooltip.DEFENSE, CheatSheetInputInfo.DEFENSE_MIN, CheatSheetInputInfo.DEFENSE_MAX, () => Calculator.Def, value => Calculator.Def = value),
            Create(StatLabel.CARE_MISTAKES, CalculatorTooltip.CARE_MISTAKES, CheatSheetInputInfo.CARE_MISTAKES_MIN, MAXIMUM_CARE_MISTAKES, () => Calculator.CareMistakes, value => Calculator.CareMistakes = value),
            Create(StatLabel.TECHNIQUES, CalculatorTooltip.TECHNIQUES, 0, MAXIMUM_TECHNIQUES, () => Calculator.Techniques, value => Calculator.Techniques = value)
        ];

        Groups = [new InputGroup(string.Empty, inputs)];

        Calculator.PropertyChanged += (_, _) => inputs.ForEach(input => input.Refresh());
    }

    private const string INTRO_TEXT = $"Well hello there!\n\nFill in the stats of your Digimon and choose your Historic Evolutions.\n\nThen tap {UiText.CALCULATE_BUTTON_TEXT} to see the result.";
    private const int MAXIMUM_TECHNIQUES = 56;
    private const int MAXIMUM_CARE_MISTAKES = 9999;

    public EvolutionCalculatorViewModel Calculator { get; } = new(INTRO_TEXT);

    public IReadOnlyList<InputGroup> Groups { get; }

    public void SpeakAgain() => Calculator.SpeakAgain();

    public void Dispose() => Calculator.Dispose();

    private static NumberInput Create(string label, string hint, long minimum, long maximum, Func<string> getter, Action<string> setter) =>
        new(label, hint, minimum, maximum, () => long.Parse(getter(), CultureInfo.InvariantCulture), value => setter(value.ToString(CultureInfo.InvariantCulture)));
}