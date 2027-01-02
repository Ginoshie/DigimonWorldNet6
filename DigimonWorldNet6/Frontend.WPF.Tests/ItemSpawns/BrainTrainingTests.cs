using System.Text;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class BrainTrainingTests
{
    private const byte PARTNER = 3;

    private const byte FIRE = 0;
    private const byte BATTLE = 1;
    private const byte FILTH = 5;
    private const byte NONE = 255;

    // The first and second move that the game tries for the specialty.
    private const byte FIRE_1 = 2;
    private const byte FIRE_2 = 5;
    private const byte BATTLE_1 = 43;
    private const byte BATTLE_2 = 44;
    private const byte FILTH_1 = 24;
    private const byte FILTH_8 = 29;

    private FakeRam _ram = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();
        _ram.WriteByte(0x1557A8, PARTNER);

        for (int move = 0; move < 58; move++)
        {
            _ram.WriteInt32(0x126054 + move * 4, 0x80000000L | (uint)(0x124C00 + move * 24));
            Write(0x124C00 + move * 24, Encoding.ASCII.GetBytes($"Move {move}\0"));
        }
    }

    [TestCase(0, 150)]
    [TestCase(149, 150)]
    [TestCase(150, 250)]
    [TestCase(750, 800)]
    [TestCase(950, 999)]
    [TestCase(998, 999)]
    [TestCase(999, null)]
    public void FindNextThreshold_ShouldGiveTheFirstOneAboveTheBrains(int brains, int? expected) => BrainTraining.FindNextThreshold(brains).ShouldBe(expected);

    [Test]
    public void TrainingMove_ShouldBeTheOneWithTheHighestChance_WhenThereAreMoreSpecialties()
    {
        // Arrange
        WritePartner([FIRE, BATTLE, FILTH], [FILTH_1, BATTLE_1, FIRE_1, FIRE_2]);

        // Act & Assert: the game has no chance for the first move of the first specialty, which also keeps back the second one.
        Read().ShouldBe(new TrainingMove($"Move {BATTLE_1}", 15));

        Learn(FIRE_1);
        Read().ShouldBe(new TrainingMove($"Move {FIRE_2}", 25));

        Learn(FIRE_2);
        Learn(BATTLE_1);
        Read().ShouldBe(new TrainingMove($"Move {FILTH_1}", 10));
    }

    [Test]
    public void TrainingMove_ShouldSkipMoves_WhenThePartnerCannotHaveThem()
    {
        // Arrange
        WritePartner([FILTH, BATTLE, NONE], [FILTH_8, BATTLE_2]);

        // Act & Assert
        Read().ShouldBe(new TrainingMove($"Move {BATTLE_2}", 13));
        Learn(BATTLE_2);
        Read().ShouldBe(new TrainingMove($"Move {FILTH_8}", 10));
    }

    [Test]
    public void TrainingMove_ShouldHaveNoChance_WhenOnlyTheFirstMoveOfTheFirstSpecialtyIsLeft()
    {
        // Arrange
        WritePartner([FIRE, NONE, NONE], [FIRE_1]);

        // Act & Assert
        Read().ShouldBe(new TrainingMove($"Move {FIRE_1}", 0));
    }

    [Test]
    public void TrainingMove_ShouldBeEmpty_WhenNothingIsLeftOrThereIsNoPartner()
    {
        // Arrange: a move of another specialty does not count.
        WritePartner([FIRE, NONE, NONE], [FIRE_1, BATTLE_1]);
        Learn(FIRE_1);

        // Act & Assert
        Read().ShouldBeNull();

        _ram.WriteByte(0x1557A8, 0);
        Read().ShouldBeNull();
    }

    private TrainingMove? Read()
    {
        using GameProgress progress = new(_ram, FakeRam.Psx);
        progress.UpdateData();

        return progress.TrainingMove;
    }

    private void WritePartner(byte[] specialties, byte[] moves)
    {
        Write(0x12CEB4 + PARTNER * 52 + 30, specialties);
        Write(0x12CEB4 + PARTNER * 52 + 35, [.. moves, .. Enumerable.Repeat(NONE, 16 - moves.Length)]);
    }

    private void Learn(byte move) => _ram.WriteByte(0x155800 + move / 8, (byte)(_ram.ReadByte(0x155800 + move / 8) | 1 << move % 8));

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            _ram.WriteByte(offset++, value);
        }
    }
}