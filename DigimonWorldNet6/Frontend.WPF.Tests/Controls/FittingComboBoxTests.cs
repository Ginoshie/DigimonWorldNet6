using System.Windows;
using DigimonWorld.Frontend.WPF.Controls;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Controls;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class FittingComboBoxTests
{
    private const string SHORT = "Short";
    private const string LONG = "A much longer text than the other one";

    [Test]
    public void Width_ShouldFitTheWidestItem_WhenAnotherItemIsSelected()
    {
        // Act
        double shortSelected = Measure([SHORT, LONG], SHORT);
        double longSelected = Measure([SHORT, LONG], LONG);
        double nothingSelected = Measure([SHORT, LONG], null);
        double onlyShort = Measure([SHORT], SHORT);

        // Assert
        shortSelected.ShouldBe(longSelected, 1);
        nothingSelected.ShouldBe(longSelected, 1);
        onlyShort.ShouldBeLessThan(shortSelected - 50);
    }

    [Test]
    public void Width_ShouldNotChange_WhenThereIsAWidestText()
    {
        // Act & Assert
        Measure([SHORT], SHORT, LONG).ShouldBe(Measure([SHORT, LONG], LONG, LONG), 1);
    }

    private static double Measure(string[] items, string? selected, string widestText = "")
    {
        FittingComboBox sut = new() { ItemsSource = items, SelectedItem = selected, WidestText = widestText };
        sut.Measure(new Size(1000, 100));

        return sut.DesiredSize.Width;
    }
}