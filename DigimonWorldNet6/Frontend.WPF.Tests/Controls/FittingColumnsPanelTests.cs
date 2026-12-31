using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Controls;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Controls;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class FittingColumnsPanelTests
{
    // The widths of the children, the width of the panel, and where the columns should start.
    [TestCase(new double[] { 50, 60, 70 }, 300, new double[] { 0, 100, 200 }, TestName = "Arrange_ShouldGiveEveryColumnTheSameWidth_WhenEverythingFits")]
    [TestCase(new double[] { 146, 36, 40 }, 300, new double[] { 0, 150, 225 }, TestName = "Arrange_ShouldTakeTheSpaceOfTheOthers_WhenOneColumnNeedsMore")]
    [TestCase(new double[] { 36, 40, 150 }, 300, new double[] { 0, 74.1, 150 }, TestName = "Arrange_ShouldTakeTheSpaceOfTheOthers_WhenTheLastColumnNeedsMore")]
    [TestCase(new double[] { 196, 196, 200 }, 300, new double[] { 0, 200, 400 }, TestName = "Arrange_ShouldKeepTheWidthOfTheColumns_WhenNoneHasRoomToSpare")]
    [TestCase(new double[] { 36, 36, 40, 146, 46, 50 }, 300, new double[] { 0, 150, 225 }, TestName = "Arrange_ShouldUseTheWidestOfEveryColumn_WhenThereAreMoreRows")]
    public void Arrange_ShouldGiveEveryColumnItsPlace(double[] widths, double panelWidth, double[] expected)
    {
        // Arrange
        FittingColumnsPanel sut = Create(widths);

        // Act
        Arrange(sut, panelWidth);

        // Assert
        sut.Children.Cast<UIElement>().Select(child => GetPlace(child).X).ShouldBe(widths.Select((_, index) => expected[index % 3]), 0.1);
    }

    [Test]
    public void Arrange_ShouldPutEveryRowBelowTheHighestOfTheRowBefore_WhenThereAreMoreRows()
    {
        // Arrange
        FittingColumnsPanel sut = Create([50, 50, 50, 50, 50, 50, 50], [10, 30, 20, 40, 5, 6, 7]);

        // Act
        Arrange(sut, 300);

        // Assert
        sut.DesiredSize.ShouldBe(new Size(158, 77));
        sut.Children.Cast<UIElement>().Select(child => GetPlace(child).Y).ShouldBe([0, 0, 0, 30, 30, 30, 70]);
    }

    [Test]
    public void Measure_ShouldNotBeWiderThanTheRoomThereIs_WhenTheColumnsAreWider()
    {
        // Act & Assert
        FittingColumnsPanel sut = Create([200, 200, 200]);
        sut.Measure(new Size(300, 100));
        sut.DesiredSize.Width.ShouldBe(300);
    }

    private static FittingColumnsPanel Create(double[] widths, double[]? heights = null)
    {
        FittingColumnsPanel panel = new() { Columns = 3 };

        foreach ((int index, double width) in widths.Index())
        {
            panel.Children.Add(new Border { Width = width, Height = heights?[index] ?? 10, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        }

        return panel;
    }

    private static void Arrange(FittingColumnsPanel panel, double width)
    {
        panel.Measure(new Size(width, 1000));
        panel.Arrange(new Rect(0, 0, width, 1000));
    }

    private static Vector GetPlace(UIElement child) => VisualTreeHelper.GetOffset(child);
}