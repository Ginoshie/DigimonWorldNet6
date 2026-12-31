using System.Diagnostics;
using MemoryAccess.Core;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.RetroArch;

[TestFixture]
public sealed class RetroArchMemoryTests
{
    private FakeRetroArch _retroArch = null!;
    private RetroArchMemory _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _retroArch = new FakeRetroArch();
        _sut = new RetroArchMemory(_retroArch.Port);
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        _retroArch.Dispose();
    }

    [Test]
    public void Read_ShouldGiveTheValuesOfTheGame_ForEverySize()
    {
        // Arrange
        new byte[] { 0x41, 0x67, 0xFF, 0x80 }.CopyTo(_retroArch.Memory, 0x12CF50);

        // Act & Assert
        _sut.ReadByte(0x12CF50).ShouldBe((byte)0x41);
        _sut.ReadInt16(0x12CF50).ShouldBe((short)0x6741);
        _sut.ReadInt32(0x12CF50).ShouldBe(unchecked((int)0x80FF6741));
        _sut.ReadBytes(0x12CF51, 2).ShouldBe([0x67, 0xFF]);
    }

    [Test]
    public void ReadBytes_ShouldGiveEverything_WhenTheBlockIsLargerThanOneAnswer()
    {
        // Arrange
        new Random(1).NextBytes(_retroArch.Memory);

        // Act
        byte[] result = _sut.ReadBytes(0x1234, 100_000);

        // Assert
        result.ShouldBe(_retroArch.Memory.AsSpan(0x1234, 100_000).ToArray());
    }

    [Test]
    public void ReadBytes_ShouldGiveEverything_WhenAnswersGetLost()
    {
        // Arrange
        new Random(1).NextBytes(_retroArch.Memory);
        _retroArch.LostAnswers = 3;

        // Act
        byte[] result = _sut.ReadBytes(0, 60_000);

        // Assert
        result.ShouldBe(_retroArch.Memory.AsSpan(0, 60_000).ToArray());
    }

    [TestCase(-4)]
    [TestCase(0x1FFFFD)]
    [TestCase(0x800000)]
    public void ReadInt32_ShouldGiveZero_WhenOutsideTheMemory(int address)
    {
        // Act & Assert
        _sut.ReadInt32(address).ShouldBe(0);
    }

    [Test]
    public void Read_ShouldFollowTheGame_WhenReadManyTimesPerSecond()
    {
        // Arrange
        _sut.ReadInt16(0x1000).ShouldBe((short)0);

        // Act
        _retroArch.WriteInt16(0x1000, 321);

        // Assert
        UiThread.TryWaitUntil(() => _sut.ReadInt16(0x1000) == 321, timeoutSeconds: 1).ShouldBeTrue();
    }

    [Test]
    public void Read_ShouldNotAskForEveryValue_WhenTheyAreCloseTogether()
    {
        // Act
        for (int i = 0; i < 200; i++)
        {
            _sut.ReadInt16(0x138460 + i * 2);
        }

        // Assert
        _retroArch.Commands.Count.ShouldBeLessThan(20);
    }

    [Test]
    public void Read_ShouldStopAsking_WhenNobodyReadsAnymore()
    {
        // Arrange
        _sut.ReadByte(0);

        // Act
        Thread.Sleep(3500);
        int count = _retroArch.Commands.Count;
        Thread.Sleep(600);

        // Assert
        _retroArch.Commands.Count.ShouldBe(count);
    }

    [Test]
    public void Write_ShouldChangeTheGameAndStay_WhileTheValueIsRefreshed()
    {
        // Arrange
        _sut.ReadInt16(0x138482);

        // Act
        _sut.WriteInt16(0x138482, 1234);
        List<short> values = [];
        UiThread.TryWaitUntil(() =>
        {
            values.Add(_sut.ReadInt16(0x138482));

            return false;
        }, timeoutSeconds: 1);

        // Assert
        values.ShouldAllBe(value => value == 1234);
        BitConverter.ToInt16(_retroArch.Memory, 0x138482).ShouldBe((short)1234);
    }

    [Test]
    public void Read_ShouldGiveTheLastValueWithoutWaiting_WhenTheGameIsFrozen()
    {
        // Arrange
        _retroArch.WriteInt16(0x1000, 5);
        _sut.ReadInt16(0x1000).ShouldBe((short)5);
        _retroArch.IsFrozen = true;
        _sut.ReadInt16(0x5000);
        Stopwatch time = Stopwatch.StartNew();

        // Act
        for (int i = 0; i < 50; i++)
        {
            _sut.ReadInt16(0x10000 + i * 0x1000);
        }

        // Assert
        _sut.ReadInt16(0x1000).ShouldBe((short)5);
        time.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(2));

        _retroArch.WriteInt16(0x1000, 6);
        _retroArch.IsFrozen = false;
        UiThread.TryWaitUntil(() => _sut.ReadInt16(0x1000) == 6, timeoutSeconds: 3).ShouldBeTrue();
    }

    [Test]
    public void Find_ShouldGiveTheGame_OnlyWhenOneIsOpen()
    {
        // Arrange
        using RetroArchSource sut = new(_retroArch.Port);

        // Act & Assert
        sut.Find().ShouldBe("playstation,dw1");

        _retroArch.Game = null;
        sut.Find().ShouldBeNull();

        _retroArch.Game = "playstation,dw1";
        _retroArch.IsFrozen = true;
        sut.Find().ShouldBeNull();
    }

    [Test]
    public void Find_ShouldGiveNull_WhenRetroArchIsNotOpen()
    {
        // Arrange
        int port = _retroArch.Port;
        _retroArch.Dispose();
        using RetroArchSource sut = new(port);

        // Act & Assert
        sut.Find().ShouldBeNull();
    }

    [Test]
    public void Write_ShouldChangeTheGame_ForEverySize()
    {
        // Act
        _sut.WriteByte(0x3FFF, 7);
        _sut.WriteInt32(0x138460, 0x12345678);
        _sut.WriteInt32(0x1FFFFE, 1);
        _sut.WriteByte(-1, 1);

        // Assert: nothing is written outside the memory.
        UiThread.TryWaitUntil(() => _retroArch.Commands.Count(command => command.StartsWith("WRITE")) == 2, timeoutSeconds: 2).ShouldBeTrue();
        UiThread.TryWaitUntil(() => BitConverter.ToInt32(_retroArch.Memory, 0x138460) == 0x12345678, timeoutSeconds: 2).ShouldBeTrue();
        _retroArch.Memory[0x3FFF].ShouldBe((byte)7);
        _retroArch.Memory[0x1FFFFE].ShouldBe((byte)0);
    }

    [Test]
    public void Write_ShouldDoNothing_WhenItIsClosed()
    {
        // Arrange
        _sut.Dispose();

        // Act
        Action act = () => _sut.WriteByte(1, 1);

        // Assert
        act.ShouldNotThrow();
        _retroArch.Memory[1].ShouldBe((byte)0);
    }

    [Test]
    public void Write_ShouldNeverGoBackToTheOldValue_WhenAnOlderAnswerComesIn()
    {
        // Arrange: the last two bytes are in the next block of 4 KB.
        const int OFFSET = 0x138FFE;
        _sut.ReadInt32(OFFSET);

        for (int value = 0x01010101; value < 0x20202020; value += 0x01010101)
        {
            // Act
            _sut.WriteInt32(OFFSET, value);

            // Assert
            Stopwatch time = Stopwatch.StartNew();

            while (time.ElapsedMilliseconds < 60)
            {
                _sut.ReadInt32(OFFSET).ShouldBe(value);
            }
        }
    }

    [Test]
    public void Memory_ShouldBeUsedUpToItsLastByte_WhenReadAndWritten()
    {
        // Arrange
        _retroArch.WriteInt16(0, 0x0102);
        _retroArch.WriteInt16(0x1FFFFE, 0x0304);

        // Act & Assert
        _sut.ReadInt16(0).ShouldBe((short)0x0102);
        _sut.ReadInt16(0x1FFFFE).ShouldBe((short)0x0304);
        _sut.WriteByte(0, 9);
        _sut.WriteByte(0x1FFFFF, 8);
        UiThread.TryWaitUntil(() => _retroArch.Memory[0] == 9 && _retroArch.Memory[0x1FFFFF] == 8, timeoutSeconds: 2).ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => _sut.ReadBytes(0, 0));
    }
}