using MemoryAccess.Core;
using MemoryAccess.MemoryValues.Digimon;
using MemoryAccess.MemoryValues.Technical;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class SharedFlagByteTests
{
    private const byte BIT_SET_BY_GAME = 1 << 4;

    private SingleByteProcessMemory _memory = null!;

    [SetUp]
    public void SetUp() => _memory = new SingleByteProcessMemory();

    [Test]
    public void RecruitmentSetter_ShouldKeepBitSetByGame_WhenCachedByteIsStale()
    {
        // Arrange
        using Recruitment sut = new(_memory, PsxRam.Empty);
        _memory.Value = BIT_SET_BY_GAME;

        // Act
        sut.Agumon = true;

        // Assert
        _memory.Value.ShouldBe((byte)(BIT_SET_BY_GAME | 1 << 3));
    }

    [Test]
    public void ConditionSetter_ShouldKeepBitSetByGame_WhenCachedByteIsStale()
    {
        // Arrange
        using ConditionStats sut = new(_memory, PsxRam.Empty);
        _memory.Value = BIT_SET_BY_GAME;

        // Act
        sut.Hungry = true;

        // Assert
        _memory.Value.ShouldBe((byte)(BIT_SET_BY_GAME | 1 << 2));
    }

    [Test]
    public void TechnicalSetter_ShouldKeepBitSetByGame_WhenCachedByteIsStale()
    {
        // Arrange
        using Technical sut = new(_memory, PsxRam.Empty);
        _memory.Value = BIT_SET_BY_GAME;

        // Act
        sut.GoldenPoopEnabled = true;

        // Assert
        _memory.Value.ShouldBe((byte)(BIT_SET_BY_GAME | 1 << 1));
    }

    private static IEnumerable<TestCaseData> TechniqueSetters()
    {
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.ProminenceBeam = true)).SetArgDisplayNames("Fire");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.MuscleCharge = true)).SetArgDisplayNames("Battle");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.SpinningShot = true)).SetArgDisplayNames("Air");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.Bug = true)).SetArgDisplayNames("Earth");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.IceStatue = true)).SetArgDisplayNames("Ice");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.AllRangeBeam = true)).SetArgDisplayNames("Mech");
        yield return new TestCaseData((Action<TechniqueStats>)(t => t.OdorSpray = true)).SetArgDisplayNames("Filth");
    }

    [TestCaseSource(nameof(TechniqueSetters))]
    public void TechniqueSetter_ShouldKeepBitSetByGame_WhenCachedByteIsStale(Action<TechniqueStats> setBitOne)
    {
        // Arrange
        using TechniqueStats sut = new(_memory, PsxRam.Empty);
        _memory.Value = BIT_SET_BY_GAME;

        // Act
        setBitOne(sut);

        // Assert
        _memory.Value.ShouldBe((byte)(BIT_SET_BY_GAME | 1 << 1));
    }

    [Test]
    public void RecruitmentSetter_ShouldClearOnlyItsOwnBit_WhenSetToFalse()
    {
        // Arrange
        using Recruitment sut = new(_memory, PsxRam.Empty);
        _memory.Value = 0xFF;

        // Act
        sut.Agumon = false;

        // Assert
        _memory.Value.ShouldBe((byte)0xF7);
    }

    private sealed class SingleByteProcessMemory : ProcessMemory
    {
        public byte Value { get; set; }

        public override byte ReadByte(IntPtr addr) => Value;

        public override void WriteByte(IntPtr addr, byte value) => Value = value;
    }
}