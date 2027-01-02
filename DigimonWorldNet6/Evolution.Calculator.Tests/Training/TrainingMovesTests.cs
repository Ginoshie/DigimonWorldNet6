using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Training;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared;
using Shared.Constants;
using Shared.Enums;
using Shouldly;

namespace Evolution.Calculator.Tests.Training;

[TestFixture]
public sealed class TrainingMovesTests
{
    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void Get_ShouldHaveMovesForEveryDigimonFromRookieOn(GameVariant variant)
    {
        foreach (DigimonName digimon in DigimonTypes.Get(variant))
        {
            // Act
            IReadOnlyList<byte> moves = TrainingMoves.Get(digimon, variant.HasFlag(GameVariant.Vice));

            // Assert
            bool isRaised = EvolutionStageMapper.Get(digimon) >= EvolutionStage.Rookie;
            (moves.Count > 0).ShouldBe(isRaised, digimon.ToString());
            moves.ShouldBeUnique();
            moves.ShouldAllBe(move => BrainTraining.GetSpecialty(move) >= 0);
        }
    }

    [Test]
    public void FindNext_ShouldEndWithNothing_WhenEveryMoveIsLearned()
    {
        foreach (bool isVice in new[] { false, true })
        {
            foreach (DigimonName digimon in DigimonTypes.Get(isVice ? GameVariant.Vice : GameVariant.Original))
            {
                // Arrange
                HashSet<byte> known = [];
                IReadOnlyList<byte> moves = TrainingMoves.Get(digimon, isVice);

                // Act & Assert: every move of the list has its turn.
                while (TrainingMoves.FindNext(digimon, isVice, known) is { } next)
                {
                    known.Add(moves.Single(move => TrainingMoves.GetName(move) == next.Name)).ShouldBeTrue();
                }

                known.Count.ShouldBe(moves.Count, digimon.ToString());
            }
        }
    }
}