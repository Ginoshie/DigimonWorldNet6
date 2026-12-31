using Shared.Constants;
using DigimonWorld.Frontend.Common.TamerVision;
using System.Globalization;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.TamerVision;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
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

    [Test]
    public void EvolutionImage_ShouldHaveNoBackground_UnlessItIsASilhouette()
    {
        // Act & Assert
        _sut.SetShowEvoCommand.Execute(null);
        _sut.SetEvoResultMaskBlurredCommand.Execute(null);
        _sut.EvoResultBlurredIsShown.ShouldBeTrue();
        _sut.EvoResultMaskBlurredIsSelected.ShouldBeTrue();
        _sut.EvoResultBackground.ShouldBeNull();

        _sut.SetEvoResultMaskDigiGuessCommand.Execute(null);
        _sut.EvoResultBackground.ShouldNotBeNull();

        _sut.SetEvoResultMaskNoneCommand.Execute(null);
        _sut.EvoResultBackground.ShouldBeNull();
        (_sut.EvoResultMaskNoneIsSelected, _sut.EvoResultMaskBlurredIsSelected, _sut.EvoResultMaskDigiGuessIsSelected, _sut.EvoResultMaskAnonymousIsSelected).ShouldBe((true, false, false, false));
        UserConfigurationManager.TamerVisionConfig.EvoResultMask.ShouldBe(EvoResultMask.None);
    }

    [Test]
    public void EveryStat_ShouldFollowTheGame_WhenItChanges()
    {
        // Act: this writes to the game, just like the cheat sheet.
        Reader.ParameterStats.CurrentHp = 11;
        Reader.ParameterStats.CurrentMp = 12;
        Reader.ParameterStats.Speed = 13;
        Reader.ConditionStats.CareMistakes = 14;
        Reader.ConditionStats.Happiness = 15;
        Reader.ConditionStats.Discipline = 16;
        Reader.ConditionStats.Battles = 17;
        Reader.ConditionStats.Tiredness = 18;
        Reader.CareStats.PoopLevel = 19;
        Reader.CareStats.PoopingTimer = 20;
        Reader.CareStats.EnergyLevel = 21;
        Reader.CareStats.HungryTimer = 22;
        Reader.CareStats.StarvationTimer = 23;
        Reader.TechniqueStats.FireTower = true;
        Reader.TechniqueStats.Tremar = true;

        // Assert
        UiThread.TryWaitUntil(() => _sut.TechniqueCount == 2, timeoutSeconds: 4);
        ShouldShowEverything(_sut);

        using TamerVisionViewModel reopened = new();
        ShouldShowEverything(reopened);

        static void ShouldShowEverything(TamerVisionViewModel page)
        {
            (page.CurrentHp, page.CurrentMp, page.Speed).ShouldBe((11, 12, 13));
            (page.CareMistakes, page.Happiness, page.Discipline, page.Battles, page.Tiredness).ShouldBe((14, 15, 16, 17, 18));
            (page.PoopLevel, page.PoopingTimer, page.EnergyLevel, page.HungryTimer, page.StarvationTimer, page.TechniqueCount).ShouldBe((19, 20, 21, 22, 23, 2));
        }
    }

    [TestCase(ActiveTimeHour.BABY1_AWAKE_PERIOD_HOURS, "Active until 19 o'clock and again after 4 o'clock (Baby1)")]
    [TestCase(ActiveTimeHour.BABY2_AWAKE_PERIOD_HOURS, "Active until 19 o'clock and again after 4 o'clock (Baby2)")]
    public void Active_ShouldTellWhenItSleeps_WhenDigimonIsABaby(short awakeTime, string expected)
    {
        // Arrange
        const int STANDARD_AWAKE_TIME = 0x0013846C;

        // Act
        Emulator.WriteInt16(STANDARD_AWAKE_TIME, awakeTime);

        // Assert
        UiThread.TryWaitUntil(() => _sut.Active == expected, timeoutSeconds: 4);
        _sut.Active.ShouldBe(expected);
        Emulator.WriteInt16(STANDARD_AWAKE_TIME, 0);
        UiThread.TryWaitUntil(() => _sut.Active != expected).ShouldBeTrue();
    }

    [Test]
    public void EvolutionSettings_ShouldTellTheViewWhatChanged_WhenChosenHereOrInTheSettings()
    {
        // Arrange
        (Action Choose, string Name)[] choices =
        [
            (() => _sut.SetShowEvoCommand.Execute(null), "show"),
            (() => _sut.SetEvoResultMaskBlurredCommand.Execute(null), "blurred"),
            (() => _sut.SetEvoResultMaskDigiGuessCommand.Execute(null), "silhouette"),
            (() => _sut.SetHideEvoCommand.Execute(null), "hide"),
            (() => _sut.SetEvoResultMaskBlurredCommand.Execute(null), "blurred while hidden"),
            (() => _sut.SetEvoResultMaskAnonymousCommand.Execute(null), "anonymous while hidden"),
            (() => _sut.SetShowEvoCommand.Execute(null), "show again"),
            (() => _sut.SetEvoResultMaskNoneCommand.Execute(null), "none"),
            (() => UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.Blurred), "blurred in the settings"),
            (() => UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.DigiGuess), "silhouette in the settings"),
            (() => UserConfigurationManager.SetTamerVisionShowEvo(false), "hide in the settings"),
            (() => UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.Anonymous), "anonymous in the settings"),
            (() => UserConfigurationManager.SetTamerVisionShowEvo(true), "show in the settings"),
            (() => UserConfigurationManager.SetTamerVisionEvoResultMask(EvoResultMask.None), "none in the settings")
        ];

        foreach ((Action choose, string name) in choices)
        {
            // Act & Assert
            _sut.ShouldTellEveryChange(choose, name);
            _sut.EvoResultBlurredIsShown.ShouldBe(_sut.ShowEvo && _sut.EvoResultMaskBlurredIsSelected);
            _sut.EvoResultDigiGuessIsShown.ShouldBe(_sut.ShowEvo && _sut.EvoResultMaskDigiGuessIsSelected);
            _sut.EvoResultImage.ShouldEndWith((_sut.ShowEvo, UserConfigurationManager.TamerVisionConfig.EvoResultMask) switch
            {
                (false, _) => "hidden-background.jpg",
                (_, EvoResultMask.DigiGuess) => "-silhouette.png",
                (_, EvoResultMask.Anonymous) => "-anon.png",
                _ => ".png"
            });
        }
    }

    [Test]
    public void Specials_ShouldOnlyBeTheOnesItHas_WhenTheDigimonIsShown()
    {
        // Arrange: Fire, Battle and nothing.
        const int SPECIALS = 0x12CED2 + GREYMON_ID * 52;
        Emulator.WriteByte(SPECIALS, 0);
        Emulator.WriteByte(SPECIALS + 1, 1);
        Emulator.WriteByte(SPECIALS + 2, 255);

        // Act
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, GREYMON_ID);
        UiThread.WaitUntil(() => _sut.DigimonType == nameof(DigimonName.Greymon), "Greymon is shown");

        // Assert
        _sut.SpecialIcons.Select(icon => icon.Special).ShouldBe([Special.Fire, Special.Battle]);
    }

    [Test]
    public void EvolutionImage_ShouldBeTheOneOfTheResult_AndEmptyForAnUltimate()
    {
        // Arrange
        _sut.SetShowEvoCommand.Execute(null);

        // Act & Assert
        _sut.ShouldTellEveryChange(() => _sut.EvolutionResult = EvolutionResult.Airdramon);
        _sut.EvoResultImage.ShouldContain("Airdramon", Case.Insensitive);
        _sut.EvolutionResult = EvolutionResult.NotApplicable;
        _sut.EvoResultImage.ShouldContain("None", Case.Insensitive);
    }

    [Test]
    public void Stats_ShouldOnlyFollowTheGame_WhileItIsConnected()
    {
        // Act & Assert
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        _sut.Hp = 5;
        UiThread.TryWaitUntil(() => _sut.Hp != 5, timeoutSeconds: 2).ShouldBeFalse();

        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        UiThread.TryWaitUntil(() => _sut.Hp == 1000, timeoutSeconds: 4).ShouldBeTrue();
    }
}