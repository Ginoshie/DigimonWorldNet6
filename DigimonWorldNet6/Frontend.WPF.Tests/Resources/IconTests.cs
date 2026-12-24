using System.Globalization;
using DigimonWorld.Frontend.WPF.Conversion;
using DigimonWorld.Frontend.WPF.Services;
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