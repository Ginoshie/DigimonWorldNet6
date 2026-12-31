using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ScriptConditionTests
{
    private const byte VARIABLE = 0x08;

    [TestCase(0, false, true, false)]
    [TestCase(1, true, false, true)]
    [TestCase(2, false, true, true)]
    [TestCase(3, true, true, false)]
    [TestCase(4, false, false, true)]
    [TestCase(5, true, false, false)]
    [TestCase(6, false, false, false)]
    public void IsMet_ShouldCompareTheVariable(byte comparison, bool whenLower, bool whenEqual, bool whenHigher)
    {
        // Arrange: variable 7 is compared with 10.
        ScriptCondition sut = new((byte)(VARIABLE | comparison), 10 << 8 | 7);

        // Act & Assert
        sut.ChecksVariable.ShouldBeTrue();
        sut.Variable.ShouldBe((byte)7);
        IsMet(9).ShouldBe(whenLower);
        IsMet(10).ShouldBe(whenEqual);
        IsMet(11).ShouldBe(whenHigher);

        bool? IsMet(byte value) => sut.IsMet(_ => throw new InvalidOperationException(), variable => variable == 7 ? value : (byte)0);
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    public void IsMet_ShouldAskForTheTrigger(byte type, bool expectedWhenSet)
    {
        // Arrange
        ScriptCondition sut = new(type, 203);

        // Act & Assert
        sut.IsTrigger.ShouldBeTrue();
        sut.IsMet(trigger => trigger == 203, _ => 0).ShouldBe(expectedWhenSet);
        sut.IsMet(_ => false, _ => 0).ShouldBe(!expectedWhenSet);
    }

    [TestCase(0x10, true, true, 4)]
    [TestCase(0x18, true, false, 4)]
    [TestCase(0x20, false, false, 6)]
    [TestCase(0x21, false, false, 6)]
    [TestCase(0x22, false, false, 4)]
    [TestCase(0x23, false, false, 4)]
    [TestCase(0x24, false, false, 6)]
    [TestCase(0x25, false, false, 8)]
    public void OtherKinds_ShouldHaveTheirOwnLengthAndNoResult(byte type, bool isJump, bool jumpsWhen, int length)
    {
        // Arrange
        ScriptCondition sut = new(type, 1);

        // Act & Assert
        (sut.IsJump, sut.JumpsWhen, sut.Length).ShouldBe((isJump, jumpsWhen, length));
        (sut.IsTrigger, sut.ChecksVariable).ShouldBe((false, false));
        sut.IsMet(_ => true, _ => 1).ShouldBeNull();
    }

    [TestCase(0x00, false, true, false, true)]
    [TestCase(0x40, false, true, true, true)]
    [TestCase(0x80, false, false, false, true)]
    public void Combine_ShouldStartOverOrUseOrOrAnd(byte type, bool bothFalse, bool onlyThis, bool onlyBefore, bool bothTrue)
    {
        // Arrange
        ScriptCondition sut = new(type, 0);

        // Act & Assert
        sut.Combine(false, false).ShouldBe(bothFalse);
        sut.Combine(false, true).ShouldBe(onlyThis);
        sut.Combine(true, false).ShouldBe(onlyBefore);
        sut.Combine(true, true).ShouldBe(bothTrue);
    }
}