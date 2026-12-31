using System.Text;
using MemoryAccess.MemoryValues.Digimon;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.MemoryValues;

[TestFixture]
public sealed class ProfileStatsTests
{
    private const int DIGIMON_TYPE = 0x1557A8;
    private const int NAME = 0x155810;
    private const int DIGIMON_DATA = 0x12CED0;
    private const int DIGIMON_DATA_SIZE = 0x34;

    private FakeRam _ram = null!;
    private ProfileStats _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _ram = new FakeRam();
        _sut = new ProfileStats(_ram, FakeRam.Psx);
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    // The game writes names in wide letters of two bytes. Without an end, the name fills all of its room.
    [TestCase("Ａｇｕ\0Ｘ", "Agu")]
    [TestCase("Ｇｒｅｙｍｏ", "Greymo")]
    [TestCase("\0", "")]
    public void Name_ShouldEndWhereTheGameEndsIt_WhenItIsRead(string inGame, string expected)
    {
        // Arrange
        _sut.Name.ShouldBe("Unknown");

        foreach ((int index, byte value) in Encoding.GetEncoding(932).GetBytes(inGame).Index())
        {
            _ram.WriteByte(NAME + index, value);
        }

        // Act
        _sut.UpdateData();

        // Assert
        _sut.Name.ShouldBe(expected);
    }

    [Test]
    public void TypeAndSpecials_ShouldBeOfTheDigimon_WhenThereIsOne()
    {
        // Arrange
        WriteDigimon(0, 90);
        WriteDigimon(1, 10);
        WriteDigimon(3, 30);

        // Act & Assert
        _ram.WriteByte(DIGIMON_TYPE, 3);
        _sut.UpdateData();
        Read().ShouldBe([30, 32, 33, 34]);

        _ram.WriteByte(DIGIMON_TYPE, 1);
        _sut.UpdateData();
        Read().ShouldBe([10, 12, 13, 14]);

        // Without a Digimon, like between two of them, the last one stays.
        _ram.WriteByte(DIGIMON_TYPE, 0);
        _sut.UpdateData();
        Read().ShouldBe([10, 12, 13, 14]);

        int[] Read() => [_sut.Type, _sut.FirstSpecial, _sut.SecondSpecial, _sut.ThirdSpecial];
    }

    private void WriteDigimon(int digimon, byte first)
    {
        for (int index = 0; index < 5; index++)
        {
            _ram.WriteByte(DIGIMON_DATA + digimon * DIGIMON_DATA_SIZE + index, (byte)(first + index));
        }
    }
}