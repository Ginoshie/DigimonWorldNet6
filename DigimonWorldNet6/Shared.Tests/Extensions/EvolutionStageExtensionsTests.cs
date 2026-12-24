using NUnit.Framework;
using Shared.Enums;
using Shared.Extensions;
using Shouldly;

namespace Shared.Tests.Extensions;

[TestFixture]
public sealed class EvolutionStageExtensionsTests
{
    [TestCase(EvolutionStage.Fresh, 6)]
    [TestCase(EvolutionStage.InTraining, 24)]
    [TestCase(EvolutionStage.Rookie, 72)]
    [TestCase(EvolutionStage.Champion, 144)]
    [TestCase(EvolutionStage.Ultimate, null)]
    public void HoursUntilEvolution_ShouldReturnAgeOfTheStage_WhenStageIsKnown(EvolutionStage stage, int? expected)
    {
        // Act & Assert
        stage.HoursUntilEvolution().ShouldBe(expected);
    }
}
