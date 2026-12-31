using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class DiscProgramTests
{
    [Test]
    public void ReadBytes_ShouldGiveTheProgram_AndZerosOutsideIt()
    {
        // Arrange: a header of 0x800 bytes, and a program of 8 bytes at address 0x1000.
        byte[] file = new byte[0x808];
        Array.Fill(file, (byte)9);
        BitConverter.GetBytes(0x80001000).CopyTo(file, 0x18);
        new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }.CopyTo(file, 0x800);
        DiscProgram sut = new(file);

        // Act & Assert
        sut.ReadBytes(0x1000, 3).ShouldBe(new byte[] { 1, 2, 3 });
        sut.ReadBytes(0x1006, 4).ShouldBe(new byte[] { 7, 8, 0, 0 });
        sut.ReadBytes(0x0FFF, 2).ShouldBe(new byte[] { 0, 0 });
        sut.ReadBytes(0x1008, 2).ShouldBe(new byte[] { 0, 0 });
        sut.ReadByte(0x1007).ShouldBe((byte)8);
        sut.ReadInt16(0x1000).ShouldBe((short)0x0201);
        sut.ReadInt32(0x1002).ShouldBe(0x06050403);
    }
}