using DigimonWorld.Frontend.Common.EvolutionCalculator;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class EvolutionCalculatorViewModelTests : ConnectedEmulatorTestBase
{
    private EvolutionCalculatorViewModel _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new EvolutionCalculatorViewModel();

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
    }

    [Test]
    public void Constructor_ShouldFillInStats_WhenEmulatorIsConnected()
    {
        // Assert
        _sut.PlayerDigimonType.ShouldBe(DigimonName.Agumon);
        _sut.Hp.ShouldBe("1000");
        _sut.Mp.ShouldBe("900");
        _sut.Off.ShouldBe("101");
        _sut.Brains.ShouldBe("104");
    }

    [Test]
    public void ManualMode_ShouldKeepEnteredValues_UntilSyncIsRequested()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);

        // Act & Assert
        _sut.Hp = "5";
        UiThread.TryWaitUntil(() => _sut.Hp != "5", timeoutSeconds: 2).ShouldBeFalse();

        DigimonStatsEventHub.SignalSyncEmulatorHp();
        _sut.Hp.ShouldBe("1000");
    }

    [Test]
    public void Calculate_ShouldReturnResultForEnteredStats_WhenButtonIsPressed()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        _sut.PlayerDigimonType = DigimonName.Koromon;
        _sut.Hp = "10";
        _sut.Mp = "10";
        _sut.Off = "1";
        _sut.Def = "90";
        _sut.Speed = "1";
        _sut.Brains = "1";

        // Act
        _sut.SetEvolutionResult.Execute(null);

        // Assert
        _sut.EvolutionResult.ShouldBe(EvolutionResult.Gabumon);
        _sut.FlipToRight.ShouldBeTrue();
    }

    [Test]
    public void Calculate_ShouldReturnNotApplicable_WhenDigimonIsUltimate()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        _sut.PlayerDigimonType = DigimonName.MetalGreymon;

        // Act
        _sut.SetEvolutionResult.Execute(null);

        // Assert
        _sut.EvolutionResult.ShouldBe(EvolutionResult.NotApplicable);
    }

    [Test]
    public void AvailableDigimon_ShouldFollowVariantAndReplaceMissingSelection_WhenVariantChanges()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        UiThread.ProcessQueue();
        _sut.PlayerDigimonType = DigimonName.Gigadramon;

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UiThread.ProcessQueue();

        // Assert
        _sut.AvailableDigimonTypes.ShouldNotContain(DigimonName.Gigadramon);
        _sut.AvailableDigimonTypes.ShouldContain(_sut.PlayerDigimonType);
    }

    [Test]
    public void AvailableDigimon_ShouldChangeOnUiThread_WhenVersionIsDetectedInTheBackground()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        List<int> threads = [];
        _sut.PropertyChanged += (_, _) => threads.Add(Environment.CurrentManagedThreadId);

        // Act
        Task.Run(() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice)).Wait();
        UiThread.WaitUntil(() => _sut.AvailableDigimonTypes.Contains(DigimonName.Gigadramon), "the Digimon are updated");

        // Assert
        threads.ShouldNotBeEmpty();
        threads.ShouldAllBe(thread => thread == Environment.CurrentManagedThreadId);
    }

    [Test]
    public void Constructor_ShouldRecognizeDigimonOfTheVersion_WhenOpenedWhileConnected()
    {
        // Arrange - ID 62 does not exist in the original game
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice | GameVariant.MyotismonPatch);
        Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 62);
        UiThread.WaitUntil(() => Reader.ProfileStats.DigimonType == 62, "the Digimon is read");

        try
        {
            // Act
            using EvolutionCalculatorViewModel sut = new();

            // Assert
            sut.PlayerDigimonType.ShouldBe(DigimonName.Myotismon);
        }
        finally
        {
            Emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 3);
            UiThread.WaitUntil(() => Reader.ProfileStats.DigimonType == 3, "the Digimon is restored");
        }
    }

    [Test]
    public void SyncButtons_ShouldEachFillInTheirOwnStat_WhenSyncIsManual()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        (Action Sync, Func<string> Get, Action<string> Set)[] stats =
        [
            (DigimonStatsEventHub.SignalSyncEmulatorHp, () => _sut.Hp, value => _sut.Hp = value),
            (DigimonStatsEventHub.SignalSyncEmulatorMp, () => _sut.Mp, value => _sut.Mp = value),
            (DigimonStatsEventHub.SignalSyncEmulatorOff, () => _sut.Off, value => _sut.Off = value),
            (DigimonStatsEventHub.SignalSyncEmulatorDef, () => _sut.Def, value => _sut.Def = value),
            (DigimonStatsEventHub.SignalSyncEmulatorSpd, () => _sut.Speed, value => _sut.Speed = value),
            (DigimonStatsEventHub.SignalSyncEmulatorBrn, () => _sut.Brains, value => _sut.Brains = value),
            (DigimonStatsEventHub.SignalSyncEmulatorWeight, () => _sut.Weight, value => _sut.Weight = value),
            (DigimonStatsEventHub.SignalSyncEmulatorCareMistakes, () => _sut.CareMistakes, value => _sut.CareMistakes = value),
            (DigimonStatsEventHub.SignalSyncEmulatorHappiness, () => _sut.Happiness, value => _sut.Happiness = value),
            (DigimonStatsEventHub.SignalSyncEmulatorDiscipline, () => _sut.Discipline, value => _sut.Discipline = value),
            (DigimonStatsEventHub.SignalSyncEmulatorBattlesCount, () => _sut.Battles, value => _sut.Battles = value),
            (DigimonStatsEventHub.SignalSyncEmulatorTechniqueCount, () => _sut.Techniques, value => _sut.Techniques = value)
        ];
        string[] expected = stats.Select(stat => stat.Get()).ToArray();

        foreach (int synced in Enumerable.Range(0, stats.Length))
        {
            foreach ((_, _, Action<string> set) in stats)
            {
                set("typed");
            }

            // Act
            stats[synced].Sync();

            // Assert
            stats.Select(stat => stat.Get()).ShouldBe(stats.Select((_, index) => index == synced ? expected[index] : "typed"));
        }

        // Act & Assert
        ClearAll();
        DigimonStatsEventHub.SignalSyncAllEmulatorParameterStats();
        stats.Select(stat => stat.Get() != "typed").ShouldBe(Enumerable.Range(0, stats.Length).Select(index => index < 6));

        ClearAll();
        DigimonStatsEventHub.SignalSyncAllEmulatorConditionStats();
        stats.Select(stat => stat.Get() != "typed").ShouldBe(Enumerable.Range(0, stats.Length).Select(index => index > 6));

        ClearAll();
        _sut.PlayerDigimonType = DigimonName.Gabumon;
        DigimonStatsEventHub.SignalSyncAllEmulatorProfileStats();
        stats.Select(stat => stat.Get() != "typed").ShouldBe(Enumerable.Range(0, stats.Length).Select(index => index == 6));
        _sut.PlayerDigimonType.ShouldBe(DigimonName.Agumon);

        _sut.PlayerDigimonType = DigimonName.Gabumon;
        DigimonStatsEventHub.SignalSyncEmulatorDigimonType();
        _sut.PlayerDigimonType.ShouldBe(DigimonName.Agumon);

        void ClearAll() => Array.ForEach(stats, stat => stat.Set("typed"));
    }

    [Test]
    public void Constructor_ShouldLeaveTheStatsAlone_WhenSyncIsManual()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);

        // Act
        using EvolutionCalculatorViewModel sut = new();

        // Assert
        sut.Hp.ShouldBe("0");

        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UiThread.TryWaitUntil(() => sut.Hp == "1000", timeoutSeconds: 4).ShouldBeTrue();
    }

    [Test]
    public void Result_ShouldBeForgotten_WhenAnotherDigimonIsChosen()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        _sut.PlayerDigimonType = DigimonName.Koromon;
        _sut.ShouldTellEveryChange(() => _sut.SetEvolutionResult.Execute(null), "calculating");
        (_sut.EvolutionResult != EvolutionResult.Unknown, _sut.FlipToRight).ShouldBe((true, true));

        // Act
        _sut.ShouldTellEveryChange(() => _sut.PlayerDigimonType = DigimonName.Tsunomon, "choosing another Digimon");

        // Assert
        (_sut.EvolutionResult, _sut.FlipToRight).ShouldBe((EvolutionResult.Unknown, false));
    }

    [Test]
    public void Stats_ShouldOnlyFollowTheGame_WhileItIsConnected()
    {
        // Act & Assert
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        _sut.Hp = "5";
        UiThread.TryWaitUntil(() => _sut.Hp != "5", timeoutSeconds: 2).ShouldBeFalse();

        // Act & Assert: changing the setting does not start it without a connection.
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UiThread.TryWaitUntil(() => _sut.Hp != "5", timeoutSeconds: 2).ShouldBeFalse();

        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        UiThread.TryWaitUntil(() => _sut.Hp == "1000", timeoutSeconds: 4).ShouldBeTrue();
    }

    [Test]
    public void Stats_ShouldStayAsTyped_WhenTheGameConnectsWhileSyncIsManual()
    {
        // Arrange
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        _sut.Hp = "5";

        // Act
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        EmulatorLinkEventHub.SignalEmulatorConnected(true);

        // Assert
        UiThread.TryWaitUntil(() => _sut.Hp != "5", timeoutSeconds: 2).ShouldBeFalse();
    }
}