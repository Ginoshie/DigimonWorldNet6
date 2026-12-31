using MemoryAccess.Disc;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class ScreenPlaceTests
{
    [TestCase("TWNA02", "TWNA13", "TOPN01", "TEND01", "TEND02")]
    [TestCase("TWNB01", "TWNB24")]
    [TestCase("GIAS06A", "GIAS06B")]
    [TestCase("TUNN07", "TUNN07_2", "TUNN07_3")]
    [TestCase("MAYO01_2", "MAYO02_2")]
    [TestCase("ROOM13", "ROOM19")]
    public void Find_ShouldGiveTheSame_WhenTheScreensAreVersionsOfOnePlace(params string[] fileNames)
    {
        // Act & Assert
        fileNames.Select(ScreenPlace.Find).Distinct().Count().ShouldBe(1);
    }

    [TestCase("TWNA02", "TWNB02")]
    [TestCase("MAYO00", "MAYO01", "MAYO01_2")]
    [TestCase("MAYO04A", "MAYO04B")]
    [TestCase("GIAS05", "GIAS06A")]
    [TestCase("ROOM10", "ROOM11", "ROOM13")]
    [TestCase("ICSA05", "ICSA07")]
    public void Find_ShouldDiffer_WhenTheScreensAreOtherPlaces(params string[] fileNames)
    {
        // Act & Assert
        fileNames.Select(ScreenPlace.Find).ShouldBeUnique();
    }

    [TestCase("MAYO02_2", "MAYO01_2")]
    [TestCase("MAYO04B", "MAYO04B")]
    [TestCase("ROOM19", "ROOM13")]
    [TestCase("GIAS06B", "GIAS06")]
    public void Find_ShouldGiveTheNameThatTheMapOfTheAreaUses_WhenTheScreenIsAnException(string fileName, string expected)
    {
        // Act & Assert
        ScreenPlace.Find(fileName).ShouldBe(expected);
    }
}