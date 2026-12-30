using DigimonWorld.Frontend.Common.Services;
using System.Globalization;
using DigimonWorld.Frontend.WPF.Conversion;
using DigimonWorld.Frontend.WPF.Services;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shouldly;
using Type = Shared.Enums.Type;

namespace Frontend.WPF.Tests.Resources;

[TestFixture]
public sealed class IconTests
{
    private static IEnumerable<DigimonName> AllDigimon =>
        new[] { GameVariant.Original, GameVariant.Vice, GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch }
            .SelectMany(DigimonTypes.Get)
            .Where(digimon => digimon != DigimonName.None)
            .Distinct();

    [TestCaseSource(nameof(AllDigimon))]
    public void DigimonIcon_ShouldExist_ForEveryDigimon(DigimonName digimon)
    {
        // Act & Assert
        AppResources.Contains(DigimonIconFactory.Create(digimon).IconPath).ShouldBeTrue();
        AppResources.Contains((string)new DigimonNameToIconPathConverter().Convert(digimon, typeof(string), null, CultureInfo.InvariantCulture)).ShouldBeTrue();
    }

    [TestCase("Greymon", "Images/Icons/Digimon/greymon-icon.png")]
    [TestCase("ModokiBetamon", "Images/Icons/Digimon/Wild/modokibetamon-icon.png")]
    [TestCase("King of Sukamon", "Images/Icons/Digimon/Wild/king of sukamon-icon.png")]
    [TestCase("Tentomon", "Images/Icons/Digimon/Wild/tentomon-icon.png")]
    [TestCase("H-Kabuterimon", "Images/Icons/Digimon/herculeskabuterimon-icon.png")]
    [TestCase("Jijimon", "Images/Icons/Digimon/Wild/jijimon-icon.png")]
    [TestCase("Market Manager", "Images/Icons/Digimon/Wild/market manager-icon.png")]
    [TestCase("Hagurumon", "Images/Icons/Digimon/Wild/hagurumon-icon.png")]
    [TestCase("No Digimon", null)]
    public void MapDigimonIcon_ShouldBeFound_WhenThereIsOne(string name, string? path)
    {
        // Act & Assert
        MapDigimonIcons.Find(name).ShouldBe(path == null ? null : "/Frontend.WPF;component/" + path);
    }

    [Test]
    public void ItemIcon_ShouldExist_ForEveryItem()
    {
        // Arrange
        IEnumerable<Item> items = Enumerable.Range(0, 128).Select(id => new Item((byte)id, "Item")).Append(new Item(126, "Weird Slime"));

        // Act & Assert
        items.ShouldAllBe(item => AppResources.Contains((string)new ItemToIconPathConverter().Convert(item, typeof(string), null, CultureInfo.InvariantCulture)));
    }

    [Test]
    public void SpecialIcon_ShouldExist_ForEverySpecial([Values(Special.Fire, Special.Battle, Special.Air, Special.Earth, Special.Ice, Special.Mech, Special.Filth)] Special special)
    {
        // Act & Assert
        AppResources.Contains(SpecialIconFactory.Create(special).IconPath).ShouldBeTrue();
    }

    [Test]
    public void TypeIcon_ShouldExist_ForEveryType([Values] Type type)
    {
        // Act & Assert
        AppResources.Contains(TypeIconFactory.Create(type).IconPath).ShouldBeTrue();
    }
}