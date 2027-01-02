using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Evolution.Calculator.Core.Training;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Evolution.Calculator.Tests.Training;

[TestFixture]
public sealed class TrainingPlannerTests
{
    private static readonly TrainingInput _agumon = new(TrainingProfiles.Get(DigimonName.Agumon), EvolutionStage.Rookie, false, false, new HashSet<TrainingStation>(), false, FoodBoost.None, 0, false);

    [Test]
    public void Plan_ShouldGiveNothing_WhenEveryGoalIsReached()
    {
        // Act
        IReadOnlyDictionary<TrainingStation, int> plan = TrainingPlanner.Plan(new Dictionary<TrainingStation, int> { [TrainingStation.Hp] = -50 }, _agumon);

        // Assert
        plan.Count.ShouldBe(6);
        plan.Values.ShouldAllBe(trainings => trainings == 0);
    }

    [Test]
    public void Plan_ShouldCountTheExtraGains()
    {
        // Act: 10 trainings of offense also give 20 speed, and 10 of defense 20 brains.
        IReadOnlyDictionary<TrainingStation, int> plan = TrainingPlanner.Plan(
            new Dictionary<TrainingStation, int> { [TrainingStation.Offense] = 80, [TrainingStation.Speed] = 36, [TrainingStation.Defense] = 80, [TrainingStation.Brains] = 20 }, _agumon);

        // Assert
        plan[TrainingStation.Offense].ShouldBe(10);
        plan[TrainingStation.Speed].ShouldBe(2);
        plan[TrainingStation.Defense].ShouldBe(10);
        plan[TrainingStation.Brains].ShouldBe(0);
    }

    [Test]
    public void Plan_ShouldNotCountTheTiredness_BecauseTheDigimonRests()
    {
        // Act
        IReadOnlyDictionary<TrainingStation, int> plan = TrainingPlanner.Plan(new Dictionary<TrainingStation, int> { [TrainingStation.Mp] = 161 }, _agumon with { Tiredness = 100 });

        // Assert
        plan[TrainingStation.Mp].ShouldBe(3);
    }

    [Test]
    public void Plan_ShouldBeTheShortest_ComparedToEveryCombination()
    {
        // Arrange
        Random random = new(1);
        StatGains hp = TrainingCalculator.Calculate(TrainingStation.Hp, _agumon).Gains;
        StatGains offense = TrainingCalculator.Calculate(TrainingStation.Offense, _agumon).Gains;
        StatGains speed = TrainingCalculator.Calculate(TrainingStation.Speed, _agumon).Gains;

        for (int i = 0; i < 200; i++)
        {
            (int neededHp, int neededOffense, int neededSpeed) = (random.Next(700), random.Next(70), random.Next(70));

            // Act
            IReadOnlyDictionary<TrainingStation, int> plan = TrainingPlanner.Plan(
                new Dictionary<TrainingStation, int> { [TrainingStation.Hp] = neededHp, [TrainingStation.Offense] = neededOffense, [TrainingStation.Speed] = neededSpeed }, _agumon);

            // Assert
            int shortest = (from a in Enumerable.Range(0, 15)
                from b in Enumerable.Range(0, 15)
                from c in Enumerable.Range(0, 15)
                where a * hp.Hp + c * speed.Hp >= neededHp && b * offense.Offense + a * hp.Offense >= neededOffense && c * speed.Speed + b * offense.Speed >= neededSpeed
                select a + b + c).Min();
            plan.Values.Sum().ShouldBe(shortest, $"{neededHp} HP, {neededOffense} offense, {neededSpeed} speed");
            (plan[TrainingStation.Hp] * hp.Hp + plan[TrainingStation.Speed] * speed.Hp).ShouldBeGreaterThanOrEqualTo(neededHp);
        }
    }
}