using MemoryAccess.MemoryValues.Digimon;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class ParameterStatsTests
{
    [Test]
    public void AreValid_ShouldOnlyBeTrue_WhenEveryStatIsPossible()
    {
        // Arrange
        ParameterStats sut = new(new FakeRam(), FakeRam.Psx);
        (Action<short> Write, short Maximum)[] stats =
        [
            (value => sut.Hp = value, 9999), (value => sut.Mp = value, 9999), (value => sut.Offense = value, 999),
            (value => sut.Defense = value, 999), (value => sut.Speed = value, 999), (value => sut.Brains = value, 999)
        ];
        sut.AreValid.ShouldBeFalse();

        foreach ((Action<short> write, _) in stats)
        {
            write(1);
        }

        sut.AreValid.ShouldBeTrue();

        // Act & Assert
        foreach ((Action<short> write, short maximum) in stats)
        {
            write(0);
            sut.AreValid.ShouldBeFalse();
            write((short)(maximum + 1));
            sut.AreValid.ShouldBeFalse();
            write(maximum);
            sut.AreValid.ShouldBeTrue();
        }
    }
}