using System.Text;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class AreaNamesTests
{
    // The game has 70 names.
    [TestCase(0, "Forest")]
    [TestCase(69, "Forest")]
    [TestCase(70, "")]
    public void Read_ShouldGiveTheNameOfTheArea_WhenTheGameHasIt(byte areaName, string expected)
    {
        // Arrange
        FakeRam ram = new();
        ram.WriteByte(0x1292D4 + 5 * 16 + 15, areaName);
        ram.WriteInt32(0x1291BC + areaName * 4, 0x80129000);
        Write(ram, 0x129000, "Forest\0Other");
        Write(ram, 0x1292D4 + 5 * 16, "MAYO04B");

        // Act & Assert
        AreaNames.Read(ram, FakeRam.Psx, 5).ShouldBe(expected);
        AreaNames.ReadFileName(ram, FakeRam.Psx, 5).ShouldBe("MAYO04B");
    }

    private static void Write(FakeRam ram, int offset, string text)
    {
        foreach ((int index, byte letter) in Encoding.ASCII.GetBytes(text).Index())
        {
            ram.WriteByte(offset + index, letter);
        }
    }
}