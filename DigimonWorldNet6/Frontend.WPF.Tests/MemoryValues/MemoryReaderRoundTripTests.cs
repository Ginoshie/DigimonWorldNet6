using System.Reflection;
using MemoryAccess.MemoryValues;
using MemoryAccess.MemoryValues.Digimon;
using MemoryAccess.MemoryValues.Tamer;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class MemoryReaderRoundTripTests
{
    private static readonly Type[] _readerTypes = typeof(MemoryValueSyncBase).Assembly.GetTypes()
        .Where(type => type.IsSubclassOf(typeof(MemoryValueSyncBase)))
        .ToArray();

    private static IEnumerable<TestCaseData> WritableProperties() =>
        from type in _readerTypes
        from property in GetProperties(type)
        where property.SetMethod?.IsPublic == true
        select new TestCaseData(type, property).SetArgDisplayNames(type.Name, property.Name);

    [TestCaseSource(nameof(WritableProperties))]
    public void Setter_ShouldChangeOnlyItsOwnValueInRam_WhenReadBack(Type readerType, PropertyInfo property)
    {
        // Arrange
        FakeRam ram = new();
        using MemoryValueSyncBase writer = CreateReader(readerType, ram);
        object expected = property.PropertyType == typeof(bool) ? true : Convert.ChangeType(7, property.PropertyType);
        Dictionary<string, object?> before = ReadAll(readerType, ram);

        // Act
        property.SetValue(writer, expected);
        Dictionary<string, object?> after = ReadAll(readerType, ram);

        // Assert
        after[property.Name].ShouldBe(expected);
        after.Where(value => !Equals(value.Value, before[value.Key])).Select(value => value.Key).ShouldBe([property.Name]);
    }

    [TestCaseSource(nameof(_readerTypes))]
    public void Empty_ShouldIgnoreWritesAndReadNothing_WhenDisconnected(Type readerType)
    {
        // Arrange
        MemoryValueSyncBase empty = (MemoryValueSyncBase)readerType.GetProperty("Empty", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
        PropertyInfo[] writableProperties = GetProperties(readerType).Where(p => p.SetMethod?.IsPublic == true).ToArray();

        // Act
        foreach (PropertyInfo property in writableProperties)
        {
            property.SetValue(empty, property.PropertyType == typeof(bool) ? true : Convert.ChangeType(7, property.PropertyType));
        }

        empty.UpdateData();

        // Assert
        foreach (PropertyInfo property in writableProperties)
        {
            property.GetValue(empty).ShouldBe(Activator.CreateInstance(property.PropertyType), property.Name);
        }
    }

    [Test]
    public void InventorySlots_ShouldNotOverlap_WhenEverySlotIsWritten()
    {
        // Arrange
        FakeRam ram = new();
        using InventoryStats writer = new(ram, FakeRam.Psx);

        // Act
        for (int slot = 0; slot < InventoryStats.SLOT_COUNT; slot++)
        {
            writer.SetItemType(slot, slot + 1);
            writer.SetItemAmount(slot, slot + 100);
        }

        writer.InventorySize = 30;

        // Assert
        using InventoryStats reader = new(ram, FakeRam.Psx);
        reader.UpdateData();

        for (int slot = 0; slot < InventoryStats.SLOT_COUNT; slot++)
        {
            reader.GetItemType(slot).ShouldBe(slot + 1);
            reader.GetItemAmount(slot).ShouldBe(slot + 100);
        }

        reader.InventorySize.ShouldBe(30);
    }

    [Test]
    public void LearnedTechniqueCount_ShouldIncludeFilth_WhenEveryTechniqueIsSetInTheCheatSheet()
    {
        // Act & Assert - 7 categories of 8 techniques, of which two count twice
        CountAllTechniques().ShouldBe(58);
    }

    [TestCase(44, 48, TestName = "LearnedTechniqueCount_ShouldCountTwice_WhenDynamiteKickIsLearned")]
    [TestCase(55, 57, TestName = "LearnedTechniqueCount_ShouldCountTwice_WhenHorizontalKickIsLearned")]
    public void LearnedTechniqueCount_ShouldCountTwice_WhenTechniqueHasTwoVariations(int firstFlag, int secondFlag)
    {
        // Arrange - the game sets both flags when the technique is learned
        FakeRam ram = new();
        long flags = 1L << firstFlag | 1L << secondFlag;

        for (int i = 0; i < sizeof(long); i++)
        {
            ram.WriteByte(0x00155800 + i, (byte)(flags >> i * 8));
        }

        using TechniqueStats sut = new(ram, FakeRam.Psx);

        // Act
        sut.UpdateData();

        // Assert
        sut.LearnedTechniqueCount().ShouldBe(2);
    }

    [TestCase(nameof(TechniqueStats.DynamiteKick), 44, 48)]
    [TestCase(nameof(TechniqueStats.HorizontalKick), 55, 57)]
    public void KickSetter_ShouldChangeBothFlags_WhenTechniqueHasTwoVariations(string technique, int firstFlag, int secondFlag)
    {
        // Arrange
        FakeRam ram = new();
        using TechniqueStats sut = new(ram, FakeRam.Psx);
        PropertyInfo property = typeof(TechniqueStats).GetProperty(technique)!;

        // Act & Assert
        property.SetValue(sut, true);
        ReadFlags().ShouldBe(1L << firstFlag | 1L << secondFlag);
        sut.LearnedTechniqueCount().ShouldBe(2);

        property.SetValue(sut, false);
        ReadFlags().ShouldBe(0);
        sut.LearnedTechniqueCount().ShouldBe(0);

        long ReadFlags() => BitConverter.ToInt64(ram.ReadBytes(0x00155800, sizeof(long)));
    }

    private static int CountAllTechniques()
    {
        FakeRam ram = new();
        using TechniqueStats sut = new(ram, FakeRam.Psx);

        foreach (PropertyInfo property in GetProperties(typeof(TechniqueStats)).Where(p => p.PropertyType == typeof(bool) && p.CanWrite))
        {
            property.SetValue(sut, true);
        }

        sut.UpdateData();

        return sut.LearnedTechniqueCount();
    }

    private static PropertyInfo[] GetProperties(Type readerType) => readerType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

    private static MemoryValueSyncBase CreateReader(Type readerType, FakeRam ram) => (MemoryValueSyncBase)Activator.CreateInstance(readerType, ram, FakeRam.Psx)!;

    private static Dictionary<string, object?> ReadAll(Type readerType, FakeRam ram)
    {
        using MemoryValueSyncBase reader = CreateReader(readerType, ram);
        reader.UpdateData();

        return GetProperties(readerType).ToDictionary(property => property.Name, property => property.GetValue(reader));
    }
}