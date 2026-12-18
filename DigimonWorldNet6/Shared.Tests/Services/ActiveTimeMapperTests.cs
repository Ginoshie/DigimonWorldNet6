using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Shared.Tests.Services;

[TestFixture]
public sealed class ActiveTimeMapperTests
{
    // Happy path: Baby1 — standardAwakeTime short-circuits regardless of start/end
    [TestCase(0, 0)]
    [TestCase(4, 19)]
    [TestCase(12, 5)]
    public void GetActiveTime_ShouldReturnBaby1_WhenStandardAwakeTimeIsBaby1(int startTime, int endTime)
    {
        // Act
        ActiveTime? result = ActiveTimeMapper.GetActiveTime(startTime, endTime, ActiveTimeHour.BABY1_AWAKE_PERIOD_HOURS);

        // Assert
        result.ShouldBe(ActiveTime.Baby1);
    }

    // Happy path: Baby2 — standardAwakeTime short-circuits regardless of start/end
    [TestCase(0, 0)]
    [TestCase(4, 19)]
    [TestCase(19, 10)]
    public void GetActiveTime_ShouldReturnBaby2_WhenStandardAwakeTimeIsBaby2(int startTime, int endTime)
    {
        // Act
        ActiveTime? result = ActiveTimeMapper.GetActiveTime(startTime, endTime, ActiveTimeHour.BABY2_AWAKE_PERIOD_HOURS);

        // Assert
        result.ShouldBe(ActiveTime.Baby2);
    }

    // Happy path: all 6 time-of-day combinations
    [Test]
    public void GetActiveTime_ShouldReturnDay_WhenStartAndEndMatchDayHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.DAY_START_HOUR, ActiveTimeHour.DAY_END_HOUR, 0)
            .ShouldBe(ActiveTime.Day);
    }

    [Test]
    public void GetActiveTime_ShouldReturnGroggy_WhenStartAndEndMatchGroggyHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.GROGGY_START_HOUR, ActiveTimeHour.GROGGY_END_HOUR, 0)
            .ShouldBe(ActiveTime.Groggy);
    }

    [Test]
    public void GetActiveTime_ShouldReturnNight_WhenStartAndEndMatchNightHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.NIGHT_START_HOUR, ActiveTimeHour.NIGHT_END_HOUR, 0)
            .ShouldBe(ActiveTime.Night);
    }

    [Test]
    public void GetActiveTime_ShouldReturnSleepy_WhenStartAndEndMatchSleepyHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.SLEEPY_START_HOUR, ActiveTimeHour.SLEEPY_END_HOUR, 0)
            .ShouldBe(ActiveTime.Sleepy);
    }

    [Test]
    public void GetActiveTime_ShouldReturnSunrise_WhenStartAndEndMatchSunriseHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.SUN_RISE_START_HOUR, ActiveTimeHour.SUN_RISE_END_HOUR, 0)
            .ShouldBe(ActiveTime.Sunrise);
    }

    [Test]
    public void GetActiveTime_ShouldReturnSunset_WhenStartAndEndMatchSunsetHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.SUNSET_START_HOUR, ActiveTimeHour.SUNSET_END_HOUR, 0)
            .ShouldBe(ActiveTime.Sunset);
    }

    // Edge case: Baby standardAwakeTime takes priority over matching time-of-day start/end
    [Test]
    public void GetActiveTime_ShouldReturnBaby1_EvenWhenStartEndMatchDayHours()
    {
        ActiveTimeMapper.GetActiveTime(ActiveTimeHour.DAY_START_HOUR, ActiveTimeHour.DAY_END_HOUR, ActiveTimeHour.BABY1_AWAKE_PERIOD_HOURS)
            .ShouldBe(ActiveTime.Baby1);
    }

    // Unhappy path: hours outside the day, or a combination that is not a known schedule
    [TestCase(-1, 10)]
    [TestCase(24, 10)]
    [TestCase(10, -1)]
    [TestCase(10, 24)]
    [TestCase(0, 0)]
    [TestCase(5, 5)]
    [TestCase(23, 23)]
    public void GetActiveTime_ShouldReturnNull_WhenScheduleIsUnknown(int startTime, int endTime)
    {
        // Act & Assert
        ActiveTimeMapper.GetActiveTime(startTime, endTime, 0).ShouldBeNull();
    }
}