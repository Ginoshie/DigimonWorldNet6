using DigimonWorld.Frontend.Common.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class DigimonMovementTests
{
    [Test]
    public void GetColor_ShouldGiveEveryDigimonItsOwnColor_UntilTheyAreAllUsed()
    {
        // Act
        List<string> colors = Enumerable.Range(0, 8).Select(DigimonMovement.GetColor).ToList();

        // Assert
        colors.ShouldBeUnique();
        colors.ShouldAllBe(color => System.Text.RegularExpressions.Regex.IsMatch(color, "^#[0-9A-F]{6}$"));
        DigimonMovement.GetColor(8).ShouldBe(colors[0]);
    }
}