using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Training;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class TrainingViewModelTests : ConnectedEmulatorTestBase
{
    private const byte MERAMON_ID = 9;
    private const int STATION_COUNTERS = 0x1384C6;
    private const int KABUTERIMON_TRIGGER = 0x1BDFCD + 219 / 8;

    private TrainingViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        // A Champion of Fire that trains offense and speed well, and can have move 5.
        Write(0x12CEB4 + MERAMON_ID * 52 + 29, [4, 0, 255, 255, 0, 0, 2, 5, .. Enumerable.Repeat((byte)255, 14)]);
        Write(0x1225BC + MERAMON_ID * 28 + 8, [80, 35, 8]);
        Emulator.WriteByte(0x1225BC + MERAMON_ID * 28 + 20, 1);
        Write(0x124C00, "Meteor\0"u8);
        Write(0x126054 + 5 * 4, [0x00, 0x4C, 0x12, 0x80]);
        Emulator.WriteByte(0x155800, 0b100);
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, MERAMON_ID);
        Reader.ParameterStats.Brains = 104;
        Reader.ConditionStats.Tiredness = 45;
        Reader.CareStats.EnergyLevel = 52;

        _sut = new TrainingViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        Reader.ConditionStats.Tiredness = 0;
        Emulator.WriteByte(0x155800, 0);
        Reader.InventoryStats.SetItemAmount(0, 0);
        Write(STATION_COUNTERS, new byte[14]);
        Write(0x1384AC, new byte[4]);
        Emulator.WriteByte(KABUTERIMON_TRIGGER, 0);
    }

    [Test]
    public void Page_ShouldFillItselfIn_WhenConnected()
    {
        // Act
        UiThread.TryWaitUntil(() => _sut.NextMove == "Meteor" && _sut.Energy == "52/80", timeoutSeconds: 4);

        // Assert
        _sut.CanEdit.ShouldBeFalse();
        _sut.InstantDisplayCommand.Execute(null);
        UiThread.WaitUntil(() => _sut.KabuterimonText == KabuterimonTrainingNarratorText.INTRO_TEXT, "Kabuterimon tells what the page is for");
        _sut.SelectedDigimon.ShouldBe(DigimonName.Meramon);
        _sut.Rows.Where(row => row.IsGood).Select(row => row.Name).ShouldBe(["Offense", "Speed"]);
        _sut.Rows.Where(row => row.IsBad).Select(row => row.Name).ShouldBe(["MP", "Brains"]);
        (_sut.Tiredness, _sut.Energy, _sut.EnergyCost).ShouldBe(("45 (tired at 70)", "52/80", 9));
        (_sut.NextMove, _sut.MoveChance, _sut.MoveBrains).ShouldBe(("Meteor", "25%", "104/150 (7 trainings)"));
        (_sut.KnownMoveCount, _sut.KnownMoves[0].IsKnown).ShouldBe(("1/10", true));

        // 9/10 for the type and 11/10 for the stage is 7 brains each time.
        _sut.Rows[5].Gain.ShouldBe("+7");
        (_sut.Rows[0].Gain, _sut.Rows[0].Extra, _sut.Rows[5].Current, _sut.Rows[0].Tiredness).ShouldBe(("+88", "+2 Off", 104, "+10"));
    }

    [Test]
    public void Kabuterimon_ShouldWarn_WhenTheNextTrainingCanCostExtra()
    {
        // Arrange
        UiThread.WaitUntil(() => _sut.Tiredness == "45 (tired at 70)", "the page is filled in");
        _sut.NextTrainingCanCostExtra.ShouldBeFalse();

        // Act & Assert: the tiredness changes in the game while the page is open.
        Emulator.WriteInt16(0x138482, 60);
        UiThread.WaitUntil(() => _sut.NextTrainingCanCostExtra, "the page follows the tiredness");
        _sut.Tiredness.ShouldBe("60 (tired at 70)");
        ShouldSay(KabuterimonTrainingNarratorText.GetTirednessWarning(70));

        _sut.RepeatIntroductionCommand.Execute(null);
        ShouldSay(KabuterimonTrainingNarratorText.INTRO_TEXT);

        _sut.SpeakAgain();
        ShouldSay(KabuterimonTrainingNarratorText.GetTirednessWarning(70));

        Emulator.WriteInt16(0x138482, 59);
        UiThread.WaitUntil(() => !_sut.NextTrainingCanCostExtra, "the Digimon has rested");
        ShouldSay(KabuterimonTrainingNarratorText.INTRO_TEXT);
    }

    private void ShouldSay(string text)
    {
        _sut.InstantDisplayCommand.Execute(null);
        UiThread.WaitUntil(() => _sut.KabuterimonText == text, text);
    }

    [Test]
    public void Upgrades_ShouldComeFromTheGame()
    {
        // Act
        Emulator.WriteByte(KABUTERIMON_TRIGGER, 1 << 219 % 8);
        Emulator.WriteInt16(STATION_COUNTERS + 2, 12);
        Emulator.WriteInt16(STATION_COUNTERS + 8, 4);
        Emulator.WriteInt16(0x1384AC, 0x16);
        Emulator.WriteInt16(0x1384AE, 12);
        Reader.InventoryStats.SetItemType(0, 33);
        Reader.InventoryStats.SetItemAmount(0, 1);
        UiThread.TryWaitUntil(() => _sut.HasTrainingManual && _sut.KabuterimonIsRecruited && _sut.Rows[1].IsUpgraded && _sut.SelectedFood != FoodBoost.None, timeoutSeconds: 4);

        // Assert: the US version also uses the counter of MP for brains.
        (_sut.KabuterimonIsRecruited, _sut.KuwagamonIsRecruited, _sut.HasTrainingManual).ShouldBe((true, false, true));
        _sut.SelectedFood.Name.ShouldBe("Hawk Radish");
        _sut.Rows.Select(row => row.IsUpgraded).ShouldBe([false, true, false, false, false, true]);
        _sut.Rows.Select(row => row.UpgradeProgress).ShouldBe(["0/10", "10/10", "0/10", "4/10", "0/10", "10/10"]);
    }
}