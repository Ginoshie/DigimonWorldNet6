using MemoryAccess.MemoryValues.Evolution;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class HistoricEvolutionsTests
{
    private const int FLAGS = 0x001BE00D;

    [Test]
    public void IsHistoricEvolution_ShouldOnlyBeTrue_WhenTheGameHasItsFlag()
    {
        // Arrange: everything is on, except the flag of Koromon.
        FakeRam ram = new();
        ram.WriteByte(FLAGS, 0xFF ^ 1 << 2);
        using HistoricEvolutions sut = new(ram, FakeRam.Psx);

        // Act
        sut.UpdateData();

        // Assert
        sut.IsHistoricEvolution(DigimonName.Botamon).ShouldBeTrue();
        sut.IsHistoricEvolution(DigimonName.Koromon).ShouldBeFalse();
        sut.IsHistoricEvolution(DigimonName.None).ShouldBeFalse();
    }
}