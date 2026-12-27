using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class EnemyMovesTests
{
    private const byte PARTNER = 1;
    private const byte DOKUNEMON = 74;

    private const byte POISON_CLAW = 37;
    private const byte DANGER_STING = 38;
    private const byte SPIT_FIRE = 2;
    private const byte FINISHER = 60;

    private const byte FILTH = 5;
    private const byte FIRE = 0;

    private FakeRam _ram = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();

        for (int place = 0; place < 8; place++)
        {
            _ram.WriteInt16(0x13CB50 + place * 196, -1);
        }

        WriteMove(POISON_CLAW, "Poison Claw\0"u8, FILTH);
        WriteMove(DANGER_STING, "Danger Sting\0"u8, FILTH);
        WriteMove(SPIT_FIRE, "Spit Fire\0"u8, FIRE);
        WriteMove(FINISHER, "Finisher\0"u8, FILTH);

        Write(0x12CEB4 + DOKUNEMON * 52, "Dokunemon\0"u8);
        Write(0x12CEB4 + DOKUNEMON * 52 + 35, [SPIT_FIRE, DANGER_STING, POISON_CLAW, FINISHER]);

        // The partner has filth as its second specialty.
        _ram.WriteByte(0x1557A8, PARTNER);
        Write(0x12CEB4 + PARTNER * 52 + 30, [3, FILTH, 0xFF]);
        Write(0x12CEB4 + PARTNER * 52 + 35, [POISON_CLAW, SPIT_FIRE, FINISHER, 0xFF]);
        Write(0x125FA4 + POISON_CLAW * 3, [30, 20, 10]);
        Write(0x125FA4 + SPIT_FIRE * 3, [30, 20, 10]);
        Write(0x125FA4 + DANGER_STING * 3, [30, 20, 10]);
    }

    [Test]
    public void Read_ShouldGiveTheChanceOfTheSpecialty_WhenThePartnerCanLearnTheMove()
    {
        // Arrange
        WriteEnemy(0, 48);

        // Act & Assert
        EnemyMoves.Read(_ram, FakeRam.Psx).ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.CanLearn, 20)]);
    }

    // Spit Fire is in the list of the partner, but not one of its specialties. For Danger Sting it is the other way around.
    [TestCase(46, "Spit Fire")]
    [TestCase(47, "Danger Sting")]
    public void Read_ShouldGiveCannotLearn_WhenTheMoveDoesNotFitThePartner(byte animation, string name)
    {
        // Arrange
        WriteEnemy(0, animation);

        // Act & Assert
        EnemyMoves.Read(_ram, FakeRam.Psx).ShouldBe([new EnemyMove("Dokunemon", name, MoveStatus.CannotLearn, 0)]);
    }

    [Test]
    public void Read_ShouldGiveLearned_WhenThePartnerKnowsTheMove()
    {
        // Arrange
        WriteEnemy(0, 48);
        _ram.WriteByte(0x155800 + POISON_CLAW / 8, 1 << POISON_CLAW % 8);

        // Act & Assert
        EnemyMoves.Read(_ram, FakeRam.Psx).ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.Learned, 0)]);
    }

    [Test]
    public void Read_ShouldGiveEveryMoveOnce_WhenThereAreMoreOfTheSameDigimon()
    {
        // Arrange: the second one also has a finisher.
        WriteEnemy(0, 46, 48);
        WriteEnemy(3, 48, 47, 49);

        // Act & Assert: the ones that can be learned come first.
        EnemyMoves.Read(_ram, FakeRam.Psx).Select(move => move.Name).ShouldBe(["Poison Claw", "Spit Fire", "Danger Sting"]);
    }

    private void WriteEnemy(int place, params byte[] animations)
    {
        _ram.WriteInt16(0x13CB50 + place * 196, DOKUNEMON);
        Write(0x15586C + place * 104, [.. animations, .. Enumerable.Repeat((byte)0xFF, 4 - animations.Length)]);
    }

    private void WriteMove(int move, ReadOnlySpan<byte> name, byte specialty)
    {
        int nameOffset = 0x124C00 + move * 24;
        _ram.WriteInt32(0x126054 + move * 4, 0x80000000L | (uint)nameOffset);
        Write(nameOffset, name);
        _ram.WriteByte(0x12623C + move * 16 + 9, specialty);
    }

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            _ram.WriteByte(offset++, value);
        }
    }
}