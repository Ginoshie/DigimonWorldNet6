using DigimonWorld.Frontend.Common.HistoricEvolutionPicker;
using Domain;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class HistoricEvolutionSyncTests : ConnectedEmulatorTestBase
{
    private const int FLAGS = 0x001BE00D;

    private HistoricEvolutionPickerViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        // The IDs of Botamon, Koromon, Agumon, Greymon and Metal Greymon.
        Emulator.WriteByte(FLAGS, 1 << 1 | 1 << 2 | 1 << 3 | 1 << 5);
        Emulator.WriteByte(FLAGS + 1, 1 << 4);
        UiThread.WaitUntil(() => Reader.HistoricEvolutions.IsHistoricEvolution(DigimonName.Greymon) && Reader.HistoricEvolutions.IsHistoricEvolution(DigimonName.MetalGreymon), "the historic evolutions are read");
        Session.HistoricEvolutions.Clear();
        _sut = new HistoricEvolutionPickerViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        Session.HistoricEvolutions.Clear();
    }

    private static IEnumerable<TestCaseData> Stages()
    {
        yield return Stage(HistoricEvolutionEventHub.SignalSyncFreshStageHistoricEvolutions, DigimonName.Botamon, DigimonName.Poyomon);
        yield return Stage(HistoricEvolutionEventHub.SignalSyncInTrainingStageHistoricEvolutions, DigimonName.Koromon, DigimonName.Tokomon);
        yield return Stage(HistoricEvolutionEventHub.SignalSyncRookieStageHistoricEvolutions, DigimonName.Agumon, DigimonName.Patamon);
        yield return Stage(HistoricEvolutionEventHub.SignalSyncChampionStageHistoricEvolutions, DigimonName.Greymon, DigimonName.Angemon);
        yield return Stage(HistoricEvolutionEventHub.SignalSyncUltimateStageHistoricEvolutions, DigimonName.MetalGreymon, DigimonName.Andromon);
    }

    [TestCaseSource(nameof(Stages))]
    public void Sync_ShouldOnlyChangeItsOwnStage(Action sync, DigimonName inGame, DigimonName notInGame)
    {
        // Arrange: chosen by the user, one of the same stage and one of another one.
        DigimonName other = inGame == DigimonName.Botamon ? DigimonName.Biyomon : DigimonName.Punimon;
        Session.HistoricEvolutions.Add(notInGame);
        Session.HistoricEvolutions.Add(other);

        // Act: twice, because nothing may be added double.
        sync();
        sync();

        // Assert
        Session.HistoricEvolutions.ShouldBe([other, inGame], ignoreOrder: true);
    }

    [Test]
    public void SyncAll_ShouldTakeEverythingFromTheGame()
    {
        // Arrange
        Session.HistoricEvolutions.Add(DigimonName.Biyomon);

        // Act
        HistoricEvolutionEventHub.SignalSyncAllStagesHistoricEvolutions();

        // Assert
        Session.HistoricEvolutions.ShouldBe([DigimonName.Botamon, DigimonName.Koromon, DigimonName.Agumon, DigimonName.Greymon, DigimonName.MetalGreymon], ignoreOrder: true);
    }

    private static TestCaseData Stage(Action sync, DigimonName inGame, DigimonName notInGame) => new TestCaseData(sync, inGame, notInGame).SetArgDisplayNames(inGame.ToString());
}