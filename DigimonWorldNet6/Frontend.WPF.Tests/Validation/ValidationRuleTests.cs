using System.Globalization;
using DigimonWorld.Frontend.WPF.Validation;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Validation;

[TestFixture]
public sealed class ValidationRuleTests
{
    [TestCase("", false)]
    [TestCase("5", true)]
    [TestCase("10", true)]
    [TestCase("4", false)]
    [TestCase("11", false)]
    [TestCase("abc", false)]
    [TestCase("7.5", false)]
    public void NumericRange_ShouldOnlyAcceptNumbersBetweenLimits_WhenLimitsAreSet(string input, bool expected)
    {
        // Arrange
        NumericRangeValidationRule sut = new() { Minimum = 5, Maximum = 10 };

        // Act & Assert
        sut.Validate(input, CultureInfo.InvariantCulture).IsValid.ShouldBe(expected);
    }
}