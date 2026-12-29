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