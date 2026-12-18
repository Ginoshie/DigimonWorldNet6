using MemoryAccess.MemoryValues.Evolution;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class EvolutionDataTests
{
    [TestCase("WereGarurumon", "Panjyamon", GameVariant.Original)]
    [TestCase("Machinedramon", "WereGarurumon", GameVariant.Vice)]
    [TestCase("Myotismon", "WereGarurumon", GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase("Machinedramon", "Panjyamon", GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase("Myotismon", "Panjyamon", GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    [TestCase("Machinedramon", "", null)]
    [TestCase("", "", null)]
    public void GetGameVariant_ShouldRecognizeVersion_WhenNamesAreKnown(string name62, string name63, GameVariant? expected)
    {
        // Arrange
        FakeRam ram = new();
        EvolutionTables tables = new((offset, value) => ram.WriteByte(offset, value));
        tables.WriteName(62, name62);
        tables.WriteName(63, name63);
        EvolutionData sut = new(ram, FakeRam.Psx);
        sut.UpdateData();

        // Act & Assert
        sut.GetGameVariant().ShouldBe(expected);
    }
}