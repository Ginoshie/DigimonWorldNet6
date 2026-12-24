using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using NUnit.Framework;
using Shared;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shared.Services;
using Shouldly;

namespace Evolution.Calculator.Tests.EvolutionPaths;

[TestFixture]
public sealed class EvolutionPathProviderTests
{
    private const GameVariant VICE_MYOTISMON = GameVariant.Vice | GameVariant.MyotismonPatch;
    private const GameVariant VICE_PANJYAMON = GameVariant.Vice | GameVariant.PanjyamonPatch;

    [TearDown]
    public void TearDown() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

    [TestCase(GameVariant.Original, DigimonName.Botamon, new[] { DigimonName.Koromon })]
    [TestCase(GameVariant.Original, DigimonName.Koromon, new[] { DigimonName.Agumon, DigimonName.Gabumon })]
    [TestCase(GameVariant.Original, DigimonName.Kunemon, new[] { DigimonName.Bakemon, DigimonName.Kabuterimon, DigimonName.Kuwagamon, DigimonName.Vegiemon })]
    [TestCase(GameVariant.Original, DigimonName.Greymon, new[] { DigimonName.MetalGreymon, DigimonName.SkullGreymon })]
    [TestCase(GameVariant.Vice, DigimonName.Greymon, new[] { DigimonName.Gigadramon, DigimonName.MetalGreymon, DigimonName.SkullGreymon })]
    [TestCase(VICE_MYOTISMON, DigimonName.Devimon, new[] { DigimonName.Myotismon, DigimonName.SkullGreymon, DigimonName.Megadramon })]
    [TestCase(VICE_PANJYAMON, DigimonName.Panjyamon, new[] { DigimonName.Gigadramon, DigimonName.MetalEtemon, DigimonName.Machinedramon })]
    public void GetEvolutionCriteria_ShouldReturnVariantSpecificEvolutionsInOrder_WhenVariantIsActive(GameVariant variant, DigimonName digimon, DigimonName[] expected)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);

        // Act & Assert
        GetEvolutionNames(digimon).ShouldBe(expected);
    }

    [TestCase(DigimonName.MetalGreymon)]
    [TestCase(DigimonName.Panjyamon)]
    [TestCase(DigimonName.None)]
    public void GetEvolutionCriteria_ShouldReturnEmpty_WhenDigimonHasNoEvolutionsInVariant(DigimonName digimon)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

        // Act & Assert
        GetEvolutionNames(digimon).ShouldBeEmpty();
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(VICE_MYOTISMON)]
    [TestCase(VICE_PANJYAMON)]
    [TestCase(VICE_MYOTISMON | GameVariant.PanjyamonPatch)]
    public void GetEvolutionCriteria_ShouldReturnOneToSixEvolutions_ForEveryNonUltimateDigimon(GameVariant variant)
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);

        foreach (DigimonName digimon in DigimonTypes.Get(variant).Where(d => EvolutionStageMapper.Get(d) != EvolutionStage.Ultimate))
        {
            // Act
            DigimonName[] result = GetEvolutionNames(digimon);

            // Assert
            result.Length.ShouldBeInRange(1, 6, $"{digimon} in {variant}");
        }
    }

    private static DigimonName[] GetEvolutionNames(DigimonName digimon) =>
        EvolutionPathProvider.GetEvolutionCriteria(digimon).Select(criteria => criteria.EvolutionResult.ToDigimonType()).ToArray();
}