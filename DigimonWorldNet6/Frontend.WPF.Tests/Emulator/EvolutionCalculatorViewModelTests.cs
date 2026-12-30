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
}