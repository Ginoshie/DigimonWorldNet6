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
    [TestCase("Restaurant", "File City")]
    [TestCase("Digimon Curling", "File City")]
    [TestCase("Costume House", "Toy Town")]
    [TestCase("Robot House", "Toy Town")]
    [TestCase("Toy Mansion", "Toy Town")]
    [TestCase("Drill Tunnel Entrance", "Drill Tunnel")]
    [TestCase("Residential Area", "Drill Tunnel")]
    [TestCase("Lava Cave", "Drill Tunnel")]
    [TestCase("Leomon Ancestor's Cave", "Drill Tunnel")]
    [TestCase("Mansion Basement", "Grey Lord's Mansion")]
    [TestCase("Underground Lab", "Grey Lord's Mansion")]
    [TestCase("Fortress Entrance", "Ogre Fortress")]
    [TestCase("Mangrove Region", "Tropical Jungle")]
    [TestCase("Sewer", "Factorial Town")]
    [TestCase("Volume Villa", "Geko Swamp")]
    [TestCase("Secret Beach Cave", "Freezeland")]
    [TestCase("Birdra Transport", "File City")]
    [TestCase("Arena Lobby", "File City")]
    [TestCase("Treasure Hunt", "File City")]
    [TestCase("Item Keeper", "File City")]
    [TestCase("Centar Clinic", "File City")]
    [TestCase("Item Shop", "File City")]
    [TestCase("Drill Tunnel 2nd floor", "Drill Tunnel")]
    [TestCase("Drill Tunnel 3rd floor", "Drill Tunnel")]
    [TestCase("Underground Pond", "Drill Tunnel")]
    [TestCase("Great Canyon Entrance", "Great Canyon")]
    [TestCase("Great Canyon Bridge", "Great Canyon")]
    [TestCase("Great Canyon Bot. Area", "Great Canyon")]
    [TestCase("Path Thru Mt. Panorama", "Mt. Panorama")]
    [TestCase("Mt. Panorama Plains", "Mt. Panorama")]
    [TestCase("Mt. Panorama Spore Area", "Mt. Panorama")]
    [TestCase("Ancient Glacial Region", "Ancient Region")]
    [TestCase("Ancient Speedy Region", "Ancient Region")]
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