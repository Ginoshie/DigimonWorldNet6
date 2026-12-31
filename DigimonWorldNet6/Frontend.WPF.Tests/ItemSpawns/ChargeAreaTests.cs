using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class ChargeAreaTests
{
    // Runs to the player who comes close, only looks at them, does nothing, and follows them from anywhere.
    [TestCase(12, 500, 4, false)]
    [TestCase(12, 0, 0, false)]
    [TestCase(2, 500, 0, false)]
    [TestCase(1, 500, 0, false)]
    [TestCase(16, 2000, 0, true)]
    [TestCase(16, 0, 0, false)]
    [TestCase(3, 1, 4, false)]
    [TestCase(4, 1, 4, false)]
    [TestCase(5, 1, 4, false)]
    [TestCase(13, 1, 4, false)]
    [TestCase(14, 1, 4, false)]
    [TestCase(6, 1, 0, true)]
    [TestCase(7, 1, 0, true)]
    [TestCase(15, 1, 0, true)]
    [TestCase(8, 500, 0, false)]
    [TestCase(11, 500, 0, false)]
    [TestCase(17, 500, 0, false)]
    public void Create_ShouldFollowTheGame_WhenDigimonBehaveDifferently(int behavior, int range, int corners, bool followsPlayer)
    {
        // Act
        ChargeArea area = ChargeArea.Create(behavior, 100, 200, range);

        // Assert
        (area.X, area.Z).ShouldBe((100, 200));
        area.Corners.Count.ShouldBe(corners);
        area.FollowsPlayer.ShouldBe(followsPlayer);
    }
}