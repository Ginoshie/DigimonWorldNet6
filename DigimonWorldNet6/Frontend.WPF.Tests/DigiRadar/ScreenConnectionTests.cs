using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class ScreenConnectionTests
{
    [Test]
    public void Direction_ShouldComeFromBothSides_AsFarAsTheyAreKnown()
    {
        // Arrange
        PicturePoint exit = new(0.5, -0.25);
        PicturePoint entrance = new(-0.125, 0.375);

        // Act & Assert
        GetDirection(exit, entrance).ShouldBe((0.625, -0.625));
        GetDirection(exit, null).ShouldBe((0.5, -0.25));
        GetDirection(null, entrance).ShouldBe((0.125, -0.375));
        GetDirection(null, null).ShouldBe((0, 0));

        static (double, double) GetDirection(PicturePoint? from, PicturePoint? to)
        {
            ScreenConnection connection = new(1, 2, from, to);

            return (connection.X, connection.Y);
        }
    }
}