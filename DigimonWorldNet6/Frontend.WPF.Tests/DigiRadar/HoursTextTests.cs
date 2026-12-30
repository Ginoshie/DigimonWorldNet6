using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class HoursTextTests
{
    [TestCase(new[] { 7, 8, 9 }, "7:00 - 10:00")]
    [TestCase(new[] { 0, 1, 22, 23 }, "22:00 - 2:00")]
    [TestCase(new[] { 21, 22, 23 }, "21:00 - 0:00")]
    [TestCase(new[] { 4, 5, 12 }, "4:00 - 6:00, 12:00 - 13:00")]
    public void Create_ShouldGiveThePeriods_WhenItIsNotAllDay(int[] hours, string expected) => HoursText.Create(hours).ShouldBe(expected);

    [Test]
    public void Create_ShouldGiveAllDay_WhenItIsEveryHour() => HoursText.Create(Enumerable.Range(0, 24).ToList()).ShouldBe("All day");

    [Test]
    public void SplitPeriods_ShouldGiveEveryPeriodWithoutAGap_WhenOneGoesOnAfterMidnight() =>
        HoursText.SplitPeriods([0, 1, 7, 8, 9, 22, 23]).Select(period => string.Join(",", period)).ShouldBe(["7,8,9", "22,23,0,1"]);
}