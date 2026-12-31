using System.Globalization;
using DigimonWorld.Frontend.WPF.Validation;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Validation;

[TestFixture]
public sealed class ValidationMessageTests
{
    [Test]
    public void Validate_ShouldTellWhatIsAllowed_WhenTheNumberIsWrong()
    {
        // Arrange
        NumericRangeValidationRule sut = new() { Minimum = 1, Maximum = 99 };

        // Act & Assert
        sut.Validate("100", CultureInfo.InvariantCulture).ErrorContent.ShouldBe("Enter a whole number between 1 and 99.");
    }
}