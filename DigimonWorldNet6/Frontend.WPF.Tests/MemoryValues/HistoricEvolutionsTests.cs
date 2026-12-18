using MemoryAccess.MemoryValues.Evolution;
using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class HistoricEvolutionsTests
{
    private const int FIRST_FLAG_BYTE = 0x001BE00D;

    private static IEnumerable<TestCaseData> DigimonIds() =>
        DigimonTypes.AllDigimonTypes
            .Where(digimon => digimon.DigimonName != DigimonName.None)
            .DistinctBy(digimon => (digimon.DigimonName, digimon.ByteValue))
            .Select(digimon => new TestCaseData(digimon.DigimonName, (int)digimon.ByteValue).SetArgDisplayNames(digimon.DigimonName.ToString(), digimon.ByteValue.ToString()));

    [TestCaseSource(nameof(DigimonIds))]
    public void IsHistoricEvolution_ShouldUseBitMatchingDigimonId_ForEveryDigimon(DigimonName digimon, int id)
    {
        // Arrange
        FakeRam ram = new();
        ram.WriteByte(FIRST_FLAG_BYTE + id / 8, (byte)(1 << id % 8));
        using HistoricEvolutions sut = new(ram, FakeRam.Psx);

        // Act
        sut.UpdateData();

        // Assert
        sut.IsHistoricEvolution(digimon).ShouldBeTrue();
    }
}