using MemoryAccess.MemoryValues.World;
using Frontend.WPF.Tests.Resources;
using DigimonWorld.Frontend.Common.Services;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using DigimonWorld.Frontend.WPF.Conversion;
using DigimonWorld.Frontend.WPF.Services;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.Conversion;

[TestFixture]
public sealed class ConverterTests
{
    [Test]
    public void VisibilityConverters_ShouldShowOrHide_DependingOnValue()
    {
        // Act & Assert
        Convert(new TrueToVisibilityConverter(), true).ShouldBe(Visibility.Visible);
        Convert(new TrueToVisibilityConverter(), false).ShouldBe(Visibility.Hidden);
        Convert(new TrueToVisibilityConverter(), null).ShouldBe(Visibility.Hidden);
        Convert(new TrueToHiddenConverter(), true).ShouldBe(Visibility.Collapsed);
        Convert(new TrueToHiddenConverter(), false).ShouldBe(Visibility.Visible);
        Convert(new IsNullOrWhitespaceToVisibilityConverter(), " ").ShouldBe(Visibility.Hidden);
        Convert(new IsNullOrWhitespaceToVisibilityConverter(), null).ShouldBe(Visibility.Hidden);
        Convert(new IsNullOrWhitespaceToVisibilityConverter(), "text").ShouldBe(Visibility.Visible);
    }

    [TestCase("Age", "Age", true)]
    [TestCase("Age", "Sleep", false)]
    [TestCase(null, "Age", false)]
    public void StringEquals_ShouldCompareWithParameter(string? value, string parameter, bool expected)
    {
        // Act & Assert
        Convert(new StringEqualsToBoolConverter(), value, parameter).ShouldBe(expected);
    }

    [Test]
    public void TooltipText_ShouldNameTheStat()
    {
        // Act & Assert
        Convert(new TooltipTextConverter(), null, "HP").ShouldBe("Synchronize HP from the emulator");
    }

    [Test]
    public void DigimonTypeContains_ShouldTellWhetherDigimonIsHistoric()
    {
        // Arrange
        DigimonTypeContainsMultiConverter sut = new();
        List<DigimonName> historic = [DigimonName.Agumon];

        // Act & Assert
        sut.Convert([historic, DigimonIconFactory.Create(DigimonName.Agumon)], typeof(bool), null!, CultureInfo.InvariantCulture).ShouldBe(true);
        sut.Convert([historic, DigimonIconFactory.Create(DigimonName.Gabumon)], typeof(bool), null!, CultureInfo.InvariantCulture).ShouldBe(false);
        sut.Convert([DependencyProperty.UnsetValue, DependencyProperty.UnsetValue], typeof(bool), null!, CultureInfo.InvariantCulture).ShouldBe(false);
    }

    private static object? Convert(IValueConverter converter, object? value, object? parameter = null) => converter.Convert(value, typeof(object), parameter, CultureInfo.InvariantCulture);

    [Test]
    public void IconConverters_ShouldGiveAPictureThatExists()
    {
        // Act & Assert
        Convert(new DigimonNameToIconPathConverter(), DigimonName.Agumon).ShouldBe("/" + ImagePath.DigimonIcon("Agumon"));
        Convert(new ItemToIconPathConverter(), new Item(1, "Small Recovery")).ShouldBe("/" + ImagePath.ItemIcon(1, "Small Recovery"));
        AppResources.Contains((string)Convert(new DigimonNameToIconPathConverter(), DigimonName.Agumon)!).ShouldBeTrue();
        Should.Throw<ArgumentNullException>(() => Convert(new DigimonNameToIconPathConverter(), null));
        Should.Throw<ArgumentException>(() => Convert(new DigimonNameToIconPathConverter(), " "));
        Should.Throw<ArgumentNullException>(() => Convert(new ItemToIconPathConverter(), null));
    }
}