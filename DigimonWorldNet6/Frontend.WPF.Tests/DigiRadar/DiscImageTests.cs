using System.Text;
using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class DiscImageTests
{
    private const int SECTOR_SIZE = 2048;

    private string _path = null!;

    [SetUp]
    public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"dw1 tool {Guid.NewGuid()}.bin");

    [TearDown]
    public void TearDown() => File.Delete(_path);

    [TestCase(true)]
    [TestCase(false)]
    public void Read_ShouldGiveTheWholeFile_WhateverItsSize(bool isRaw)
    {
        foreach (int size in new[] { 0, 1, SECTOR_SIZE - 1, SECTOR_SIZE, SECTOR_SIZE + 1, 3 * SECTOR_SIZE })
        {
            // Arrange
            byte[] file = Enumerable.Range(0, size).Select(i => (byte)(i * 7 + i / SECTOR_SIZE + 1)).ToArray();
            Write(isRaw, file, size);

            // Act & Assert
            new DiscImage(_path).Read("FILE.DAT").ShouldBe(file);
        }
    }

    [TestCase(-1, 10)]
    [TestCase(20, -1)]
    [TestCase(20, SECTOR_SIZE + 1)]
    [TestCase(21, 1)]
    public void Read_ShouldThrow_WhenTheImageDoesNotHaveThatPart(int sector, int size)
    {
        // Arrange
        Write(false, new byte[SECTOR_SIZE], size, sector);
        DiscImage sut = new(_path);

        // Act
        Action act = () => sut.Read("FILE.DAT");

        // Assert
        act.ShouldThrow<EndOfStreamException>().Message.ShouldBe("The image does not have this part.");
    }

    [Test]
    public void Read_ShouldWork_WhileAnotherProgramHasTheFileOpenAndRemovesIt()
    {
        // Arrange
        Write(false, [1, 2, 3], 3);
        using FileStream other = new(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);

        // Act & Assert
        new DiscImage(_path).Read("file.dat").ShouldBe(new byte[] { 1, 2, 3 });
    }

    [Test]
    public void Files_ShouldBeFoundInEverySectorOfAFolder()
    {
        // Arrange: the first sector of the folder has no room for the last file.
        byte[] image = Create([5], 1, 20, 2);
        Entry("LAST.DAT;1", 20, 1, 0).CopyTo(image, 19 * SECTOR_SIZE);
        File.WriteAllBytes(_path, image);

        // Act
        DiscImage sut = new(_path);

        // Assert
        sut.Contains("FILE.DAT").ShouldBeTrue();
        sut.Contains("last.dat").ShouldBeTrue();
        sut.Contains("LAST").ShouldBeFalse();
        sut.HasFileOf("LAST").ShouldBeTrue();
        sut.HasFileOf("OTHER").ShouldBeFalse();
        sut.Contains("\0").ShouldBeFalse();
    }

    private void Write(bool isRaw, byte[] file, int size, int sector = 20)
    {
        byte[] image = Create(file, size, sector, 1);
        File.WriteAllBytes(_path, isRaw ? image.Chunk(SECTOR_SIZE).SelectMany(data => new byte[24].Concat(data).Concat(Enumerable.Repeat((byte)0xEE, 280))).ToArray() : image);
    }

    private static byte[] Create(byte[] file, int size, int sector, int folderSectors)
    {
        byte[] image = new byte[(20 + (file.Length + SECTOR_SIZE - 1) / SECTOR_SIZE) * SECTOR_SIZE];
        "CD001"u8.CopyTo(image.AsSpan(16 * SECTOR_SIZE + 1));
        Entry("\0", 18, folderSectors * SECTOR_SIZE, 2).CopyTo(image, 16 * SECTOR_SIZE + 156);
        byte[][] entries = [Entry("\0", 18, folderSectors * SECTOR_SIZE, 2), Entry("\u0001", 18, folderSectors * SECTOR_SIZE, 2), Entry("FILE.DAT;1", sector, size, 0)];
        entries.SelectMany(entry => entry).ToArray().CopyTo(image, 18 * SECTOR_SIZE);
        file.CopyTo(image, 20 * SECTOR_SIZE);

        return image;
    }

    private static byte[] Entry(string name, int sector, int size, byte flags)
    {
        byte[] entry = new byte[33 + name.Length + 1];
        entry[0] = (byte)entry.Length;
        BitConverter.GetBytes(sector).CopyTo(entry, 2);
        BitConverter.GetBytes(size).CopyTo(entry, 10);
        entry[25] = flags;
        entry[32] = (byte)name.Length;
        Encoding.ASCII.GetBytes(name).CopyTo(entry, 33);

        return entry;
    }
}