using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using DigimonWorld.Frontend.WPF.Validation;
using DigimonWorld.Frontend.WPF.Validation.CombatStats;
using DigimonWorld.Frontend.WPF.Validation.Configuration;
using DigimonWorld.Frontend.WPF.Validation.NonCombatStats;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Validation;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class ValidationRuleTests
{
    [TestCase(typeof(HpStringValidationRule), 0, 9999)]
    [TestCase(typeof(MpStringValidationRule), 0, 9999)]
    [TestCase(typeof(OffenseStringValidationRule), 0, 999)]
    [TestCase(typeof(DefenseStringValidationRule), 0, 999)]
    [TestCase(typeof(SpeedStringValidationRule), 0, 999)]
    [TestCase(typeof(BrainsStringValidationRule), 0, 999)]
    [TestCase(typeof(WeightValidationRule), 0, 99)]
    [TestCase(typeof(HappinessValidationRule), -100, 100)]
    [TestCase(typeof(DisciplineValidationRule), 0, 100)]
    [TestCase(typeof(TechniquesValidationRule), 0, 56)]
    [TestCase(typeof(ZeroToHundredStringValidationRule), 0, 100)]
    public void Validate_ShouldOnlyAcceptWholeNumbersInRange_ForEveryStat(Type ruleType, int minimum, int maximum)
    {
        // Arrange
        ValidationRule rule = (ValidationRule)Activator.CreateInstance(ruleType)!;

        // Act & Assert
        IsValid(rule, minimum.ToString()).ShouldBeTrue();
        IsValid(rule, maximum.ToString()).ShouldBeTrue();
        IsValid(rule, (minimum - 1).ToString()).ShouldBeFalse();
        IsValid(rule, (maximum + 1).ToString()).ShouldBeFalse();
        IsValid(rule, "abc").ShouldBeFalse();
        IsValid(rule, "1.5").ShouldBeFalse();
    }

    [TestCase(typeof(BattlesValidationRule))]
    [TestCase(typeof(CareMistakesValidationRule))]
    public void Validate_ShouldAcceptEveryWholePositiveNumber_WhenTheStatHasNoMaximum(Type ruleType)
    {
        // Arrange
        ValidationRule rule = (ValidationRule)Activator.CreateInstance(ruleType)!;

        // Act & Assert
        IsValid(rule, "0").ShouldBeTrue();
        IsValid(rule, "12345").ShouldBeTrue();
        IsValid(rule, "-1").ShouldBeFalse();
        IsValid(rule, "abc").ShouldBeFalse();
        IsValid(rule, "1.5").ShouldBeFalse();
    }

    [TestCase(typeof(HpStringValidationRule), true)]
    [TestCase(typeof(OffenseStringValidationRule), true)]
    [TestCase(typeof(WeightValidationRule), true)]
    [TestCase(typeof(HappinessValidationRule), true)]
    [TestCase(typeof(DisciplineValidationRule), true)]
    [TestCase(typeof(TechniquesValidationRule), true)]
    [TestCase(typeof(BattlesValidationRule), true)]
    [TestCase(typeof(CareMistakesValidationRule), true)]
    [TestCase(typeof(ZeroToHundredStringValidationRule), false)]
    public void Validate_ShouldOnlyAcceptAnEmptyField_WhenTheStatMayBeEmpty(Type ruleType, bool expected)
    {
        // Arrange
        ValidationRule rule = (ValidationRule)Activator.CreateInstance(ruleType)!;

        // Act & Assert
        IsValid(rule, string.Empty).ShouldBe(expected);
    }

    [TestCase("", true)]
    [TestCase("5", true)]
    [TestCase("10", true)]
    [TestCase("4", false)]
    [TestCase("11", false)]
    [TestCase("abc", false)]
    public void NumericRange_ShouldOnlyAcceptNumbersBetweenLimits_WhenLimitsAreSet(string input, bool expected)
    {
        // Arrange
        NumericRangeValidationRule sut = new() { Minimum = 5, Maximum = 10 };

        // Act & Assert
        sut.Validate(input, CultureInfo.InvariantCulture).IsValid.ShouldBe(expected);
    }

    private static bool IsValid(ValidationRule rule, string input)
    {
        TextBox textBox = new();
        textBox.SetBinding(TextBox.TextProperty, new Binding(nameof(Source.Value)) { Source = new Source(input), Mode = BindingMode.OneWay });

        return rule.Validate(textBox.GetBindingExpression(TextBox.TextProperty), CultureInfo.InvariantCulture).IsValid;
    }

    private sealed class Source(string value)
    {
        public string Value { get; } = value;
    }
}