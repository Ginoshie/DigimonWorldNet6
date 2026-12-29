using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class DiscScreenTests
{
    [TestCase("Native Forest", "Native Forest")]
    [TestCase("Kunemon's Bed", "Native Forest")]
    [TestCase("Coela Point", "Native Forest")]
    [TestCase("Digimon Bridge", "Native Forest")]
    [TestCase("Great Canyon Top Area", "Great Canyon")]
    [TestCase("Monochrome Shop", "Great Canyon")]
    [TestCase("Amida Forest", "Tropical Jungle")]
    [TestCase("Foot of Mt. Panorama", "Mt. Panorama")]
    [TestCase("Ancient Dino Region", "Ancient Region")]
    [TestCase("Overdell Cemetery", "Overdell")]
    [TestCase("Ice Sanctuary", "Ice Sanctuary")]
    [TestCase("Green Gym", "File City")]
    [TestCase("Jijimon's house", "File City")]
    [TestCase("Secret Item Shop", "File City")]
    [TestCase("Dragon Eye Lake", "Native Forest")]
    public void Area_ShouldBeTheLargerArea_WhenTheScreenIsPartOfIt(string areaName, string expected)
    {
        // Act & Assert
        new DiscScreen(1, areaName, "PLACE").Area.ShouldBe(expected);
    }

    [Test]
    public void IsIn_ShouldGiveBothAreas_WhenTheScreenIsForCurling()
    {
        // Arrange
        DiscScreen sut = new(1, "Digimon Curling", "PLACE");

        // Act & Assert
        sut.IsIn("File City").ShouldBeTrue();
        sut.IsIn("Freezeland").ShouldBeTrue();
        sut.IsIn("Native Forest").ShouldBeFalse();
    }
}