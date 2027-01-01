using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class PossibleSpawnsTests
{
    private const byte RECRUITED = 203;
    private const byte PROGRESS_VARIABLE = 5;
    private const byte ROLL = 9;

    [TestCase(0x00, RECRUITED, 0)]
    [TestCase(0x0A, PROGRESS_VARIABLE, 3)]
    public void GetPlaces_ShouldGiveBothDigimon_WhenThePlayerDecidesWhichOneIsThere(byte condition, byte argument, byte value)
    {
        // Arrange: place 0 when the condition is met, and otherwise place 1.
        PossibleSpawns sut = new(new GameScript([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x19, 0, condition, 0, argument, value, 0x10, 0, 28, 0, 0x19, 0,
            0x47, 70, 1, 1, 0xFE, 0,
            0x47, 71, 0, 0, 0xFE, 0]));

        // Act
        List<(byte Place, IReadOnlyList<double> Chances, bool IsEnemy)> places = sut.GetPlaces(1);

        // Assert
        places.Select(place => (place.Place, place.IsEnemy)).ShouldBe([((byte)1, true), ((byte)0, false)]);
        places.ShouldAllBe(place => place.Chances.Count == 24 && place.Chances.All(chance => chance == 1));
        sut.GetPlaces(2).ShouldBeEmpty();
    }

    [Test]
    public void GetPlaces_ShouldLeaveOutWhoIsOnlyThereDuringTheIntro_WhenTheProgressIsNotKnown()
    {
        // Arrange: trigger 55 is only set while the player is in the house of Jijimon for the first time. Then place 1 is used, and otherwise place 0.
        PossibleSpawns sut = new(new GameScript([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x19, 0, 0x00, 0, 55, 0, 0x10, 0, 28, 0, 0x19, 0,
            0x47, 70, 0, 0, 0xFE, 0,
            0x47, 71, 1, 0, 0xFE, 0]));

        // Assert
        sut.GetPlaces(1).ShouldHaveSingleItem().Place.ShouldBe((byte)0);
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void GetPlaces_ShouldOnlyGiveWhoIsThere_WhenTheProgressIsKnown(bool isRecruited, byte expectedPlace)
    {
        // Arrange: place 0 before it is recruited, and place 1 after that.
        GameScript script = new([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x19, 0, 0x00, 0, RECRUITED, 0, 0x10, 0, 28, 0, 0x19, 0,
            0x47, 70, 0, 1, 0xFE, 0,
            0x47, 71, 1, 0, 0xFE, 0]);
        PossibleSpawns sut = new(script, trigger => trigger == RECRUITED && isRecruited);

        // Assert
        sut.GetPlaces(1).ShouldHaveSingleItem().Place.ShouldBe(expectedPlace);
        sut.CanPlace(digimon => digimon == 71).ShouldBe(isRecruited);
        sut.CanPlace(digimon => digimon == 70).ShouldBe(!isRecruited);
        new PossibleSpawns(script).CanPlace(digimon => digimon is 70 or 71).ShouldBeTrue();
    }

    [Test]
    [CancelAfter(5000)]
    public void CanPlace_ShouldLookBehindEveryAnswer_WhenAConversationGoesBackToTheQuestion()
    {
        // Arrange: a question with two answers. The first one asks it again, and the second one places a Digimon.
        PossibleSpawns sut = new(new GameScript([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x10, 2, 16, 0, 20, 0,
            0x16, 0, 10, 0,
            0x47, 70, 0, 0, 0x16, 0, 10, 0]));

        // Assert
        sut.CanPlace(digimon => digimon == 70).ShouldBeTrue();
        sut.CanPlace(digimon => digimon == 71).ShouldBeFalse();
    }

    [TestCase(true, true, true)]
    [TestCase(false, true, false)]
    [TestCase(false, false, true)]
    public void IsAvailable_ShouldOnlyBeFalse_WhenTheScriptWaitsForSomethingElse(bool isDone, bool isInScript, bool expected)
    {
        // Arrange: placed when the condition is met.
        GameScript digimonScript = new([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x19, 0, 0x00, 0, RECRUITED, 0, 0x18, 0, 26, 0, 0x19, 0,
            0x47, 70, 0, 0, 0xFE, 0]);

        // Assert
        PossibleSpawns.IsAvailable(digimonScript, new GameScript([]), 1, _ => isDone, digimon => digimon == (isInScript ? 70 : 71)).ShouldBe(expected);
    }

    [Test]
    public void GetItems_ShouldGiveTheHighestChance_WhenItDependsOnThePlayer()
    {
        // Arrange: always when recruited, and otherwise when a roll from 0 to 3 is 0.
        PossibleSpawns always = new(new GameScript(CreateItemScript(true)));
        PossibleSpawns rolled = new(new GameScript(CreateItemScript(false)));

        // Assert
        always.GetItems().ShouldBe([((byte)40, 1, (short)1, (short)2)]);
        rolled.GetItems().ShouldBe([((byte)40, 0.25, (short)1, (short)2)]);
        rolled.GetItemChance(40).ShouldBe(0.25);
        rolled.GetItemChance(41).ShouldBe(0);
    }

    private static byte[] CreateItemScript(bool canBeCertain) =>
    [
        0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0, 0,
        0x19, 0, 0x00, 0, canBeCertain ? RECRUITED : (byte)54, 0, (byte)(canBeCertain ? 0x10 : 0x18), 0, 38, 0, 0x19, 0,
        0x24, 0, ROLL, 3,
        0x19, 0, 0x08, 0, ROLL, 0, 0x18, 0, 44, 0, 0x19, 0,
        0x74, 40, 1, 0, 2, 0,
        0xFE, 0
    ];

    [TestCase("Centarumon", false, false)]
    [TestCase("Centarumon", true, true)]
    [TestCase("Jijimon", false, true)]
    public void IsInCity_ShouldOnlyBeFalse_WhenARecruitHasNotJoined(string name, bool hasJoined, bool expected) =>
        RecruitScript.IsInCity(name, id => id == 36 ? "Centarumon" : "Jijimon" + (id == 60 ? "" : "?"), trigger => hasJoined && trigger == 236).ShouldBe(expected);

    [TestCase(1, 0)]
    [TestCase(0, 1)]
    public void GetPlaces_ShouldTellThatItIsAnEnemy_WhenTheScriptPlacesItOnlyOnceAsOne(byte first, byte second)
    {
        // Arrange: both ways of the script use the same place.
        PossibleSpawns sut = new(new GameScript([0, 0, 1, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x19, 0, 0x00, 0, RECRUITED, 0, 0x10, 0, 28, 0, 0x19, 0,
            0x47, 70, 3, first, 0xFE, 0,
            0x47, 71, 3, second, 0xFE, 0]));

        // Act & Assert
        sut.GetPlaces(1).ShouldHaveSingleItem().IsEnemy.ShouldBeTrue();
    }

    [Test]
    public void GetItems_ShouldAddUpTheChances_WhenARollHasMoreOutcomes()
    {
        // Arrange: the item is there for a roll of 0, and also for a roll of 1 from 0 to 3.
        PossibleSpawns sut = new(new GameScript([0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0, 0,
            0x24, 0, ROLL, 3,
            0x19, 0, 0x08, 0, ROLL, 0, 0x10, 0, 38, 0, 0x08, 0, ROLL, 1, 0x10, 0, 38, 0, 0x19, 0,
            0xFE, 0, 0, 0,
            0x74, 40, 1, 0, 2, 0, 0xFE, 0]));

        // Act & Assert
        sut.GetItemChance(40).ShouldBe(0.5);
    }
}