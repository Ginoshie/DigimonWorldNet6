using System.Text;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ScreenItemsTests
{
    [Test]
    public void Read_ShouldAddUpTheChancesOfASpot_AndPutTheMostLikelyOnesFirst()
    {
        // Arrange: item 128 does not exist, and item 3 never appears.
        FakeRam ram = new();
        WriteName(ram, 1, "Meat");
        WriteName(ram, 2, " Steak ");
        WriteName(ram, 127, "Last Item");
        WriteName(ram, 128, "No Item");
        (byte, double, short, short)[] spawns = [(1, 0.2, 5, 6), (1, 0.1, 5, 6), (1, 0.2, 5, 7), (1, 0.05, 4, 6), (2, 0.8, 1, 1), (2, 0.7, 1, 1), (127, 0.4, 9, 9), (128, 1, 2, 2), (3, 0, 3, 3)];
        Item meat = new(1, "Meat"), steak = new(2, "Steak"), last = new(127, "Last Item");

        // Act
        ScreenItems result = ScreenItems.Read(ram, FakeRam.Psx, spawns, item => item == 1 ? 0.9 : 0.5 - item / 1000d);

        // Assert
        result.Spots.Select(spot => (spot.Item, (int)spot.TileX, (int)spot.TileY, Math.Round(spot.Chance, 6))).ShouldBe([(steak, 1, 1, 1), (last, 9, 9, 0.4), (meat, 5, 6, 0.3), (meat, 5, 7, 0.2), (meat, 4, 6, 0.05)]);
        result.Items.ShouldBe([new PossibleItem(meat, 0.9), new PossibleItem(steak, 0.498), new PossibleItem(last, 0.373)]);
    }

    private static void WriteName(FakeRam ram, int item, string name)
    {
        foreach ((int index, byte letter) in Encoding.ASCII.GetBytes(name).Index())
        {
            ram.WriteByte(0x1269DC + item * 32 + index, letter);
        }
    }
}