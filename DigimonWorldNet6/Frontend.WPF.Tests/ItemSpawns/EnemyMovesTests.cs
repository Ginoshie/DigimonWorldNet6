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
    private List<(int Digimon, IReadOnlyList<byte> Animations)> _enemies = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();
        _enemies = [];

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
        AddEnemy(48);

        // Act & Assert
        Read().ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.CanLearn, 20)]);
    }

    // Spit Fire is in the list of the partner, but not one of its specialties. For Danger Sting it is the other way around.
    [TestCase(46, "Spit Fire")]
    [TestCase(47, "Danger Sting")]
    public void Read_ShouldGiveCannotLearn_WhenTheMoveDoesNotFitThePartner(byte animation, string name)
    {
        // Arrange
        AddEnemy(animation);

        // Act & Assert
        Read().ShouldBe([new EnemyMove("Dokunemon", name, MoveStatus.CannotLearn, 0)]);
    }

    [Test]
    public void Read_ShouldGiveLearned_WhenThePartnerKnowsTheMove()
    {
        // Arrange
        AddEnemy(48);
        _ram.WriteByte(0x155800 + POISON_CLAW / 8, 1 << POISON_CLAW % 8);

        // Act & Assert
        Read().ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.Learned, 0)]);
    }

    [Test]
    public void Read_ShouldGiveEveryMoveOnce_WhenThereAreMoreOfTheSameDigimon()
    {
        // Arrange: the second one also has a finisher.
        AddEnemy(46, 48);
        AddEnemy(48, 47, 49);

        // Act & Assert: the ones that can be learned come first.
        Read().Select(move => move.Name).ShouldBe(["Poison Claw", "Spit Fire", "Danger Sting"]);
    }

    private List<EnemyMove> Read() => EnemyMoves.Read(_ram, FakeRam.Psx, _enemies, EnemyMoves.ReadPartner(_ram, FakeRam.Psx));

    private void AddEnemy(params byte[] animations) => _enemies.Add((DOKUNEMON, animations));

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

    [Test]
    public void Read_ShouldLeaveOut_WhatTheGameDoesNotHave()
    {
        // Arrange: move 57 is the last one that is not a finisher. A Digimon has 16 places for moves, and the first animation of a move is 46.
        WriteMove(57, "Last Move\0"u8, FILTH);
        WriteMove(58, "First Finisher\0"u8, FILTH);
        Write(0x12CEB4 + DOKUNEMON * 52 + 35 + 14, [58, 57]);
        Write(0x12CEB4, "Player\0"u8);
        Write(0x12CEB4 + 35, [SPIT_FIRE]);
        AddEnemy(45, 46 + 14, 46 + 15, 46 + 16);
        _enemies.Add((0, [46]));
        _enemies.Add((-1, [46]));
        _enemies.Add((DigimonNames.COUNT, [46]));
        _enemies.Add((DigimonNames.COUNT + 1, [46]));

        // Act & Assert
        Read().Select(move => (move.Digimon, move.Name)).ShouldBe([("Dokunemon", "Last Move"), ("Player", "Spit Fire")]);
    }

    [Test]
    public void Read_ShouldGiveTheChanceOfTheFirstSpecialty_AndNothingWithoutAPartner()
    {
        // Arrange
        AddEnemy(48);
        _ram.WriteByte(0x12CEB4 + PARTNER * 52 + 30, FILTH);

        // Act & Assert
        Read().ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.CanLearn, 30)]);
        EnemyMoves.Read(_ram, FakeRam.Psx, _enemies, null).ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.Unknown, 0)]);
    }

    [Test]
    public void Read_ShouldGiveCannotLearn_WhenTheGameHasNoChanceForIt()
    {
        // Arrange
        AddEnemy(48);
        _ram.WriteByte(0x125FA4 + POISON_CLAW * 3 + 1, 0);

        // Act & Assert
        Read().ShouldBe([new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.CannotLearn, 0)]);
    }
}