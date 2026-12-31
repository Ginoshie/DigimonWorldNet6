using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class RecruitScriptTests
{
    private const byte KUNEMON = 32;
    private const byte KUNEMON_TRIGGER = 200 + KUNEMON;

    // The place of the first command, after the section list.
    private const byte START = 10;

    private static readonly byte[] _recruitKunemon = [0x1C, 0, KUNEMON_TRIGGER, 0];

    [Test]
    public void GetRecruits_ShouldGiveTheDigimon_WhenItJoinsAfterAConversation()
    {
        // Act: a text with a line break and an empty character in the middle, then a question with two answers.
        List<byte> recruits = Read([0x1A, 0, 0x82, 0x67, 0, 0, 0x81, 0x48, 0x0D, 0, 0, 0, 0x10, 2, START + 22, 0, START + 18, 0, 0xFE, 0, 0xFE, 0, .. _recruitKunemon]);

        // Assert
        recruits.ShouldBe([KUNEMON]);
    }

    [TestCase(0x20, 6)]
    [TestCase(0x22, 4)]
    [TestCase(0x25, 8)]
    public void GetRecruits_ShouldGiveTheDigimon_WhenItAsksForSomethingFirst(byte condition, byte length)
    {
        // Act: a stat, a technique or money.
        byte otherwise = (byte)(START + length + 12);
        List<byte> recruits = Read([0x19, 0, condition, .. new byte[length - 1], 0x18, 0, otherwise, 0, 0x19, 0, 0x64, 1, 0xFE, 0, .. _recruitKunemon]);

        // Assert
        recruits.ShouldBe([KUNEMON]);
    }

    [Test]
    public void GetRecruits_ShouldBeEmpty_WhenTheTriggerIsOnlyInAText()
    {
        // Act & Assert
        Read([0x1A, 0, 0x82, .. _recruitKunemon, 0x82, 0, 0]).ShouldBeEmpty();
    }

    [Test]
    public void GetRecruits_ShouldBeEmpty_WhenTheTriggerIsLeftFromAnotherScript()
    {
        // Act & Assert
        Read([0xFE, 0, .. _recruitKunemon]).ShouldBeEmpty();
    }

    // Koromon, a wild Dokunemon and one that is no Digimon.
    [TestCase(202)]
    [TestCase(215)]
    [TestCase(216)]
    [TestCase(229)]
    [TestCase(243)]
    [TestCase(244)]
    [TestCase(259)]
    [TestCase(230)]
    [TestCase(274)]
    [TestCase(150)]
    public void GetRecruits_ShouldBeEmpty_WhenTheTriggerIsNotOfARecruit(int trigger)
    {
        // Act & Assert
        Read([0x1C, 0, (byte)trigger, (byte)(trigger >> 8)]).ShouldBeEmpty();
    }

    // The second section is a battle with something else.
    [TestCase(START, true)]
    [TestCase(START + 8, false)]
    public void GetRecruits_ShouldTellWhetherItFights_WhenThereIsABattle(byte recruitSection, bool fights)
    {
        // Arrange
        byte otherSection = (byte)(START + 4);
        byte[] script = [0, 0, 6, 0, (byte)(recruitSection + 4), 0, 7, 0, (byte)(otherSection + 4), 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x66, 0, 0x16, 0, START + 12, 0, 0xFE, 0, .. _recruitKunemon, 0xFE, 0];

        // Act & Assert
        new RecruitScript(new GameScript(script)).GetRecruits().ShouldBe([(KUNEMON, fights)]);
    }

    [Test]
    public void GetRecruits_ShouldStop_WhenTheScriptGoesBackOrIsNotLoaded()
    {
        // Act & Assert
        Read([.. _recruitKunemon, 0x16, 0, START, 0]).ShouldBe([KUNEMON]);
        new RecruitScript(new GameScript([])).GetRecruits().ShouldBeEmpty();
        new RecruitScript(new GameScript(new byte[0x4000])).GetRecruits().ShouldBeEmpty();
    }

    private static List<byte> Read(byte[] commands) => new RecruitScript(new GameScript([0, 0, 6, 0, START, 0, 0xFF, 0xFF, 0xFF, 0xFF, .. commands, 0xFE, 0])).GetRecruits().Select(recruit => recruit.Digimon).ToList();

    [TestCase(203)]
    [TestCase(214)]
    [TestCase(217)]
    [TestCase(258)]
    public void GetRecruits_ShouldGiveTheDigimon_WhenItIsAtTheEdgeOfTheTriggers(int trigger)
    {
        // Act & Assert
        Read([0x1C, 0, (byte)trigger, (byte)(trigger >> 8)]).ShouldHaveSingleItem().ShouldBe((byte)(trigger - 200));
    }

    // The game has two IDs for some Digimon, and only one of them joins.
    [TestCase(210, true)]
    [TestCase(220, true)]
    [TestCase(211, false)]
    public void IsInCity_ShouldBeTrue_WhenOneOfTheIdsHasJoined(int trigger, bool expected)
    {
        // Act & Assert
        RecruitScript.IsInCity("Numemon", id => id is 10 or 20 ? "Numemon" : "Other", isSet => isSet == trigger).ShouldBe(expected);
    }

    [Test]
    public void GetRecruits_ShouldBeInOrderAndTellThatItFights_WhenOnlyOneOfItsSectionsHasABattle()
    {
        // Arrange: a section with the last Digimon and Kunemon after a battle, and one with only Kunemon.
        byte[] script = [0, 0, 6, 0, 18, 0, 7, 0, 30, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 0,
            0x66, 0, 0x1C, 0, 258 & 0xFF, 1, .. _recruitKunemon, 0xFE, 0,
            .. _recruitKunemon, 0xFE, 0];

        // Act & Assert
        new RecruitScript(new GameScript(script)).GetRecruits().ShouldBe([(KUNEMON, true), ((byte)58, true)]);
    }
}