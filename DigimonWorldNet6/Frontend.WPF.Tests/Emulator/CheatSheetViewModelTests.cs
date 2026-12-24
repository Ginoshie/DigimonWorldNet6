using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class CheatSheetViewModelTests : ConnectedEmulatorTestBase
{
    private const byte AGUMON_BIT = 1 << 3;
    private const byte BETAMON_BIT = 1 << 4;

    private CheatSheetViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        Emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, 0);
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 101);
        UiThread.WaitUntil(() => !Reader.Recruitment.Agumon && Reader.ParameterStats.Offense == 101, "the default values are read");

        _sut = new CheatSheetViewModel();
    }

    [TearDown]
    public void TearDown() => _sut.Dispose();

    [Test]
    public void EditedValue_ShouldBeWrittenToGame_WhenChanged()
    {
        // Act
        _sut.StatOffense.Value = 250;

        // Assert
        Emulator.ReadByte(FakeEmulatorProcess.OFFENSE).ShouldBe((byte)250);
    }

    [Test]
    public void LockedValue_ShouldBeRestored_WhenGameChangesIt()
    {
        // Arrange
        _sut.StatOffense.Value = 200;
        _sut.StatOffense.IsLocked = true;

        // Act
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 50);

        // Assert
        UiThread.TryWaitUntil(() => Emulator.ReadByte(FakeEmulatorProcess.OFFENSE) == 200).ShouldBeTrue();
    }

    [Test]
    public void UnlockedValue_ShouldFollowGame_WhenGameChangesIt()
    {
        // Act
        Emulator.WriteInt16(FakeEmulatorProcess.OFFENSE, 77);

        // Assert
        UiThread.TryWaitUntil(() => _sut.StatOffense.Value == 77).ShouldBeTrue();
    }

    [Test]
    public void LockedRecruit_ShouldNotUndoRecruitGainedInGame_WhenTheyShareAByte()
    {
        // Arrange
        MemoryValueViewModel agumon = _sut.RecruitmentZonesLeft.Concat(_sut.RecruitmentZonesRight).SelectMany(zone => zone.Recruitments).Single(recruit => recruit.Label == "Agumon");
        agumon.Value = true;
        agumon.IsLocked = true;

        // Act - the game recruits Betamon, then several lock writes pass
        Emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, AGUMON_BIT | BETAMON_BIT);
        UiThread.TryWaitUntil(() => Emulator.ReadByte(FakeEmulatorProcess.RECRUITMENT) != (AGUMON_BIT | BETAMON_BIT), timeoutSeconds: 1).ShouldBeFalse();

        // Assert
        Emulator.ReadByte(FakeEmulatorProcess.RECRUITMENT).ShouldBe((byte)(AGUMON_BIT | BETAMON_BIT));
    }
}