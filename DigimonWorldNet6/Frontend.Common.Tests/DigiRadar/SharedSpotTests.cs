using DigimonWorld.Frontend.Common.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Common.Tests.DigiRadar;

[TestFixture]
public sealed class SharedSpotTests
{
    private static readonly MapPoint _position = new(100, 100);

    [Test]
    public void Lines_ShouldStopBeforeTheIcons_AndBeFadedForWhoIsGone()
    {
        // Act
        SharedSpot sut = new(_position, [(new MapPoint(140, 100), false), (new MapPoint(100, 60), true)]);

        // Assert: from the edge of the dot to 3 pixels before the icon.
        sut.Lines.ShouldBe($"M {new MapPoint(103.5, 100)} L {new MapPoint(120, 100)}");
        sut.FadedLines.ShouldBe($"M {new MapPoint(100, 96.5)} L {new MapPoint(100, 80)}");
        sut.DotOpacity.ShouldBe(1);
    }

    [Test]
    public void Lines_ShouldBeInOneShape_AndLeaveOutTheIconsThatAreTooClose()
    {
        // Act
        SharedSpot sut = new(_position, [(new MapPoint(140, 100), true), (new MapPoint(110, 100), true), (new MapPoint(60, 100), true)]);

        // Assert
        sut.Lines.ShouldBeEmpty();
        sut.FadedLines.ShouldBe($"M {new MapPoint(103.5, 100)} L {new MapPoint(120, 100)} M {new MapPoint(96.5, 100)} L {new MapPoint(80, 100)}");
        sut.DotOpacity.ShouldBe(0.5);
    }

    [Test]
    public void Equals_ShouldCompareThePlaceAndTheIcons()
    {
        // Arrange
        SharedSpot sut = new(_position, [(new MapPoint(140, 100), true)]);
        SharedSpot same = new(_position, [(new MapPoint(140, 100), true)]);

        // Act & Assert
        sut.Equals((object)same).ShouldBeTrue();
        sut.GetHashCode().ShouldBe(same.GetHashCode());
        sut.Equals(new SharedSpot(_position, [(new MapPoint(140, 100), false)])).ShouldBeFalse();
        sut.Equals(new SharedSpot(new MapPoint(1, 100), [(new MapPoint(140, 100), true)])).ShouldBeFalse();
        sut.Equals(null).ShouldBeFalse();
        sut.Equals("text").ShouldBeFalse();
    }
}