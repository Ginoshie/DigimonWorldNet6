using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using DigimonWorld.Frontend.Handheld.Controls;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class ScaledViewTests
{
    [AvaloniaTest]
    public void Measure_ShouldNotThrow_WhenTheWindowHasNoSizeYet()
    {
        // Arrange
        ScaledView sut = new() { Child = new Border() };

        // Act
        Action act = () =>
        {
            sut.Measure(default);
            sut.Arrange(default);
        };

        // Assert
        act.ShouldNotThrow();
    }

    [AvaloniaTest]
    public void Arrange_ShouldGiveTheChildTheSameWidth_WhenTheScreenIsLarger()
    {
        // Arrange
        Border child = new();
        ScaledView sut = new() { Child = child };

        // Act
        sut.Measure(new Size(1120, 976));
        sut.Arrange(new Rect(0, 0, 1120, 976));

        // Assert
        child.Bounds.Size.ShouldBe(new Size(560, 488));
    }
}