using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.ItemSpawns;
using Frontend.WPF.Tests.Emulator;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
[Category("Emulator")]
public sealed class ItemSpawnsViewModelTests : ConnectedEmulatorTestBase
{
    [Test]
    public void Spawns_ShouldFollowTheScreen_WhenThePlayerEntersAnotherOne()
    {
        // Arrange
        using ItemSpawnsViewModel sut = new();
        sut.Message.ShouldBe("No items can appear on this screen.");

        Write(0x1269DC + 40 * 32, "Steak\0"u8);
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        // A mushroom at 50%, then a steak that is always there.
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 110, 99, 0x19, 0, 0x0B, 0, 110, 49, 0x18, 0, 32, 0, 0x19, 0, 0x74, 69, 61, 0, 64, 0, 0x74, 40, 1, 0, 1, 0, 0xFE, 0]);
        Emulator.WriteByte(0x134DA8, 1);

        // Act
        UiThread.WaitUntil(() => sut.Spawns.Count == 2, "the items are shown");

        // Assert
        sut.Spawns.Select(spawn => spawn.Item).ShouldBe(["Steak", "Happymushrm"]);
        sut.Message.ShouldBeEmpty();
    }

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            Emulator.WriteByte(offset++, value);
        }
    }
}