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
        _sut.PlayerDigimonType = DigimonName.Gigadramon;

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

        // Assert
        _sut.AvailableDigimonTypes.ShouldNotContain(DigimonName.Gigadramon);
        _sut.AvailableDigimonTypes.ShouldContain(_sut.PlayerDigimonType);
    }
}