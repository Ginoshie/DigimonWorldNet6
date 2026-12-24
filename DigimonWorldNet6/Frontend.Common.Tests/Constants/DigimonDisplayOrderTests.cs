using DigimonWorld.Frontend.Common.Constants;
using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shouldly;

namespace Frontend.Common.Tests.Constants;

[TestFixture]
public sealed class DigimonDisplayOrderTests
{
    [Test]
    public void Get_ShouldReturnEveryDigimonInTheGameOnce_ForEveryStage(
        [Values(
            GameVariant.Original,
            GameVariant.Vice,
            GameVariant.Vice | GameVariant.MyotismonPatch,
            GameVariant.Vice | GameVariant.PanjyamonPatch,
            GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
        GameVariant variant,
        [Values] EvolutionStage stage)
    {
        // Act
        DigimonName[] result = DigimonDisplayOrder.Get(variant, stage);

        // Assert
        result.ShouldBe(DigimonTypes.Get(variant).Where(digimon => digimon.EvolutionStage() == stage), ignoreOrder: true);
    }
}
