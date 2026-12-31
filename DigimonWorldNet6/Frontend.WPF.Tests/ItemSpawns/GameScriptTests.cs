using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class GameScriptTests
{
    [Test]
    public void GetNext_ShouldGiveEveryPlace_WhereTheScriptCanGoOn()
    {
        // Act & Assert: a question, a jump, a jump that comes back, a switch and a normal command.
        GetNext(0x10, 2, 30, 0, 44, 1).ShouldBe([30, 300]);
        GetNext(0x16, 0, 44, 1).ShouldBe([300]);
        GetNext(0x13, 0, 44, 1).ShouldBe([300, 4]);
        GetNext(0x18, 0, 2, 0, 30, 0, 44, 1).ShouldBe([30, 300]);
        GetNext(0x11, 0).ShouldBe([2]);
        GetNext(0xFE, 0).ShouldBeEmpty();
        GetNext().ShouldBeEmpty();
    }

    [Test]
    public void GetNext_ShouldGiveTheJumpsAndTheEnd_WhenItIsAnIf()
    {
        // Act: trigger 5, or else go to 40. Money above 1, or else go to 50.
        IEnumerable<int> result = GetNext(0x19, 0, 0x00, 0, 5, 0, 0x18, 0, 40, 0, 0x25, 0, 1, 0, 0, 0, 0, 0, 0x10, 0, 50, 0, 0x19, 0);

        // Assert
        result.ShouldBe([40, 50, 24]);
    }

    [TestCase(0x11, 2)]
    [TestCase(0x7B, 2)]
    [TestCase(0x1C, 4)]
    [TestCase(0x4B, 4)]
    [TestCase(0x7E, 4)]
    [TestCase(0x14, 6)]
    [TestCase(0xFB, 6)]
    [TestCase(0x4E, 8)]
    [TestCase(0x7C, 8)]
    [TestCase(0x2C, 10)]
    [TestCase(0x7D, 10)]
    [TestCase(0x75, 12)]
    [TestCase(0xFE, null)]
    [TestCase(0x16, null)]
    public void GetLength_ShouldKnowEveryCommand(int command, int? expected)
    {
        // Act & Assert
        new GameScript([0, 0, (byte)command, 0, 0]).GetLength(2).ShouldBe(expected);
    }

    [Test]
    public void GetLength_ShouldFindTheEnd_WhenItIsAListOrAText()
    {
        // Act & Assert
        new GameScript([0x6B, 0, 1, 2, 3, 0xFF, 9]).GetLength(0).ShouldBe(6);
        new GameScript([0x1A, 0, 0x82, 0x67, 0, 0, 0x11, 0]).GetLength(0).ShouldBe(6);
        // The empty character in the middle does not end it.
        new GameScript([0x1A, 0, 0x82, 0x67, 0, 0, 0x81, 0x48, 0, 0, 0xFE, 0]).GetLength(0).ShouldBe(10);
        new GameScript([0x11, 0, 0x6B, 0, 1, 0xFF, 9]).GetLength(2).ShouldBe(4);
        // The next characters are the lowest one that belongs to a text, and the first one that is a command.
        new GameScript([0x1A, 0, 0x82, 0x67, 0, 0, 0x80, 0x48, 0, 0, 0xFE, 0]).GetLength(0).ShouldBe(10);
        new GameScript([0x1A, 0, 0x82, 0x67, 0, 0, 0xFB, 0x48, 0, 0, 0xFE, 0]).GetLength(0).ShouldBe(6);
        // A text can be the last thing in the script.
        new GameScript([0x1A, 0, 0x82, 0x67]).GetLength(0).ShouldBe(6);
    }

    [Test]
    public void GetReachable_ShouldEnd_WhenTheScriptGoesRound()
    {
        // Act & Assert: the command at 6 is never reached.
        new GameScript([0x11, 0, 0x16, 0, 0, 0, 0x11, 0]).GetReachable(0).ShouldBe([0, 2]);
    }

    [Test]
    public void FindSection_ShouldGiveNull_WhenTheScriptDoesNotHaveIt()
    {
        // Arrange
        GameScript sut = new([0, 0, 1, 0, 14, 0, 44, 1, 16, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFE, 0, 0xFE, 0]);

        // Act & Assert
        sut.GetSections().ShouldBe([(1, 14), (300, 16)]);
        sut.FindSection(300).ShouldBe(16);
        sut.FindSection(2).ShouldBeNull();
        new GameScript([]).FindSection(1).ShouldBeNull();
    }

    private static IEnumerable<int> GetNext(params byte[] script) => new GameScript(script).GetNext(0);
}