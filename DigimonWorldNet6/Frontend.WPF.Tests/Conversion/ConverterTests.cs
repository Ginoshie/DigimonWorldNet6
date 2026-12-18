using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Conversion;
using DigimonWorld.Frontend.WPF.Services;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper.Converters;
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

    [Test]
    public void DiagonalPath_ShouldRunFromSourceCenterToTargetEdge()
    {
        // Act
        PathGeometry result = (PathGeometry)new DiagonalPathConverter().Convert([0.0, 0.0, 148.0, 100.0], typeof(Geometry), "48", CultureInfo.InvariantCulture);

        // Assert - 100 wide gap: 52 straight, diagonal, then 16 straight
        PathFigure figure = result.Figures.Single();
        figure.StartPoint.ShouldBe(new Point(24, 24));
        figure.Segments.Cast<LineSegment>().Select(segment => segment.Point).ShouldBe([new Point(100, 24), new Point(132, 124), new Point(148, 124)]);
    }

    [Test]
    public void DiagonalPath_ShouldReturnUnset_WhenPositionsAreMissing()
    {
        // Arrange
        DiagonalPathConverter sut = new();

        // Act & Assert
        sut.Convert([0.0, 0.0], typeof(Geometry), "48", CultureInfo.InvariantCulture).ShouldBe(DependencyProperty.UnsetValue);
        sut.Convert([0.0, DependencyProperty.UnsetValue, 1.0, 1.0], typeof(Geometry), "48", CultureInfo.InvariantCulture).ShouldBe(DependencyProperty.UnsetValue);
    }

    private static object? Convert(IValueConverter converter, object? value, object? parameter = null) => converter.Convert(value, typeof(object), parameter, CultureInfo.InvariantCulture);
}