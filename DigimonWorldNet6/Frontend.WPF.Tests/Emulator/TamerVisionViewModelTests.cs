using DigimonWorld.Frontend.Common.TamerVision;
using System.Globalization;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.TamerVision;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class TamerVisionViewModelTests : ConnectedEmulatorTestBase
{
    private const byte AGUMON_ID = 3;
    private const byte GREYMON_ID = 5;
    private const byte METAL_GREYMON_ID = 12;

    private TamerVisionViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, AGUMON_ID);
        Emulator.WriteInt16(FakeEmulatorProcess.HP, 1000);
        Emulator.WriteInt16(FakeEmulatorProcess.SLEEPY_HOUR, 19);
        UiThread.WaitUntil(() => Reader.ProfileStats is { DigimonType: AGUMON_ID, SleepyHour: 19 } && Reader.ParameterStats.Hp == 1000, "the default stats are read");

        _sut = new TamerVisionViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        UserConfigurationManager.SetTamerVisionShowEvo(false);
        UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.None);
    }

    [Test]
    public void Constructor_ShouldShowCurrentStats_WhenEmulatorIsConnected()
    {
        // Assert
        _sut.DigimonType.ShouldBe(nameof(DigimonName.Agumon));
        _sut.Hp.ShouldBe(1000);
        _sut.Offense.ShouldBe(101);
        _sut.Brains.ShouldBe(104);
        _sut.EvoReadyAge.ShouldBe(72);
        _sut.Active.ShouldContain("from 4 o'clock till 19 o'clock");
    }

    [Test]
    public void Stats_ShouldFollowGame_WhenDigimonEvolves()
    {
        // Act
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, GREYMON_ID);
        Emulator.WriteInt16(FakeEmulatorProcess.HP, 2000);

        // Assert
        UiThread.WaitUntil(() => _sut.DigimonType == nameof(DigimonName.Greymon) && _sut.Hp == 2000, "Greymon is shown");
        _sut.EvoReadyAge.ShouldBe(144);
    }

    [Test]
    public void EvolutionResult_ShouldBeNotApplicable_WhenDigimonIsUltimate()
    {
        // Act
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, METAL_GREYMON_ID);

        // Assert
        UiThread.TryWaitUntil(() => _sut.EvolutionResult == EvolutionResult.NotApplicable).ShouldBeTrue();
        _sut.DigimonType.ShouldBe(nameof(DigimonName.MetalGreymon));
    }

    [Test]
    public void EvolutionImage_ShouldFollowSettings_WhenShownHiddenOrMasked()
    {
        // Act & Assert
        _sut.SetShowEvoCommand.Execute(null);
        _sut.SetEvoResultMaskDigiGuessCommand.Execute(null);
        _sut.EvoResultImage.ToString(CultureInfo.InvariantCulture).ShouldEndWith("-silhouette.png");
        _sut.EvoResultDigiGuessIsShown.ShouldBeTrue();

        _sut.SetEvoResultMaskAnonymousCommand.Execute(null);
        _sut.EvoResultImage.ToString(CultureInfo.InvariantCulture).ShouldEndWith("-anon.png");

        _sut.SetHideEvoCommand.Execute(null);
        _sut.EvoResultImage.ToString(CultureInfo.InvariantCulture).ShouldEndWith("hidden-background.jpg");
        UserConfigurationManager.TamerVisionConfig.ShowEvo.ShouldBeFalse();
    }

    [Test]
    public void Stats_ShouldKeepUpdating_WhenActivityScheduleIsUnknown()
    {
        // Act
        Emulator.WriteInt16(FakeEmulatorProcess.SLEEPY_HOUR, 5);
        Emulator.WriteInt16(FakeEmulatorProcess.HP, 3000);

        // Assert
        UiThread.TryWaitUntil(() => _sut.Hp == 3000, timeoutSeconds: 4).ShouldBeTrue();
        UiThread.TryWaitUntil(() => _sut.Active == "Active from 4 o'clock till 5 o'clock").ShouldBeTrue();
    }

    [Test]
    public void EvoReadyAge_ShouldBeEmptyAndRecover_WhenDigimonIsUltimateForAWhile()
    {
        // Act
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, METAL_GREYMON_ID);
        UiThread.WaitUntil(() => _sut.EvolutionResult == EvolutionResult.NotApplicable, "the Ultimate is shown");

        // Assert
        _sut.EvoReadyAge.ShouldBeNull();

        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, GREYMON_ID);
        UiThread.TryWaitUntil(() => _sut.EvoReadyAge == 144).ShouldBeTrue();
    }
}