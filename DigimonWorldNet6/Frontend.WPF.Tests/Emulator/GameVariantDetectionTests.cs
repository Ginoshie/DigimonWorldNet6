using DigimonWorld.Frontend.Common.EvolutionCalculator;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using Domain;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
[Apartment(ApartmentState.STA)]
public sealed class GameVariantDetectionTests
{
    private const GameVariant BOTH_PATCHES = GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch;

    private FakeEmulatorProcess _emulator = null!;
    private readonly List<IDisposable> _disposables = [];

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        Session.HistoricEvolutions.Clear();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetAutoDetectGameVariant(true);
        _emulator = new FakeEmulatorProcess();
        LiveMemoryReader.Instance.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _disposables.ForEach(disposable => disposable.Dispose());
        _disposables.Clear();
        _emulator.Dispose();
        UiThread.WaitUntil(() => !LiveMemoryReader.Instance.Connected, "the emulator is disconnected");
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetAutoDetectGameVariant(true);
        File.Delete(UserConfigurationManager.ConfigFilePath);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void Connection_ShouldShowDigimonOfTheLoadedVersion_WhenConnected()
    {
        // Arrange
        EvolutionCalculatorViewModel viewModel = new();
        _disposables.Add(viewModel);
        WriteNames("Myotismon", "Panjyamon");
        _emulator.WriteByte(FakeEmulatorProcess.DIGIMON_TYPE, 63);

        // Act
        _emulator.InsertGame();
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.Connected, "the emulator is connected");

        // Assert
        CurrentVariant.ShouldBe(BOTH_PATCHES);
        UserConfigurationManager.GetConfiguration().EvolutionCalculatorConfig.GameVariant.ShouldBe(BOTH_PATCHES);
        UiThread.WaitUntil(() => viewModel.PlayerDigimonType == DigimonName.Panjyamon, "the Digimon is shown");
        viewModel.AvailableDigimonTypes.ShouldContain(DigimonName.Myotismon);
    }

    [Test]
    public void Connection_ShouldFollowAnotherVersion_WhenItIsLoadedInTheSameEmulator()
    {
        // Arrange
        WriteNames("Machinedramon", "WereGarurumon");
        _emulator.InsertGame();
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.Connected, "the emulator is connected");
        CurrentVariant.ShouldBe(GameVariant.Vice);

        // Act
        WriteNames("WereGarurumon", "Panjyamon\0\0\0\0");

        // Assert
        UiThread.WaitUntil(() => CurrentVariant == GameVariant.Original, "the original game is recognized");
    }

    [Test]
    public void Disconnection_ShouldKeepTheLastVersion_WhenEmulatorIsClosed()
    {
        // Arrange
        WriteNames("Myotismon", "Panjyamon");
        _emulator.WriteInt16(FakeEmulatorProcess.HP, 0);

        // Act - the version is known before a save is loaded
        _emulator.InsertGame();
        UiThread.WaitUntil(() => CurrentVariant == BOTH_PATCHES, "the version is recognized");
        LiveMemoryReader.Instance.Connected.ShouldBeFalse();
        _emulator.Dispose();
        UiThread.TryWaitUntil(() => CurrentVariant != BOTH_PATCHES, timeoutSeconds: 3).ShouldBeFalse();
    }

    [Test]
    public void Connection_ShouldKeepTheChosenVersion_WhenDetectionIsOff()
    {
        // Arrange
        UserConfigurationManager.SetAutoDetectGameVariant(false);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        WriteNames("Myotismon", "Panjyamon");

        // Act
        _emulator.InsertGame();
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.Connected, "the emulator is connected");

        // Assert - the game has both patches, but the choice stays
        UiThread.TryWaitUntil(() => CurrentVariant != GameVariant.Vice, timeoutSeconds: 3).ShouldBeFalse();
    }

    [Test]
    public void Connection_ShouldDetectTheVersionAgain_WhenDetectionIsTurnedBackOn()
    {
        // Arrange
        UserConfigurationManager.SetAutoDetectGameVariant(false);
        WriteNames("Myotismon", "Panjyamon");
        _emulator.InsertGame();
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.Connected, "the emulator is connected");

        // Act
        UserConfigurationManager.SetAutoDetectGameVariant(true);

        // Assert
        UiThread.WaitUntil(() => CurrentVariant == BOTH_PATCHES, "the version is recognized");
    }

    private static GameVariant CurrentVariant => UserConfigurationManager.EvolutionCalculatorConfig.GameVariant;

    private void WriteNames(string name62, string name63)
    {
        EvolutionTables tables = new(_emulator.WriteByte);
        tables.WriteName(62, name62);
        tables.WriteName(63, name63);
    }
}