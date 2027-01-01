using System.Reactive.Linq;
using MemoryAccess.MemoryValues.World;
using Shared.Enums;
using Shared.Services;
using MemoryAccess;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class LiveMemoryReaderConnectionTests
{
    private static LiveMemoryReader Sut => LiveMemoryReader.Instance;

    private FakeEmulatorProcess? _emulator;

    [TearDown]
    public void TearDown()
    {
        _emulator?.Dispose();
        _emulator = null;
        UiThread.WaitUntil(() => !Sut.Connected, "the emulator is disconnected");
    }

    [Test]
    public void Start_ShouldConnectAndReadStats_WhenEmulatorIsOpenedLater()
    {
        // Arrange
        Sut.Start();
        Sut.Connected.ShouldBeFalse();

        // Act
        _emulator = new FakeEmulatorProcess().InsertGame();
        UiThread.WaitUntil(() => Sut.Connected, "the emulator is connected");

        // Assert
        Sut.ParameterStats.Hp.ShouldBe((short)1000);
        Sut.ParameterStats.Mp.ShouldBe((short)900);
        Sut.ParameterStats.Brains.ShouldBe((short)104);
        Sut.ProfileStats.DigimonType.ShouldBe((byte)3);
    }

    [Test]
    public void Start_ShouldKeepTrying_WhenEmulatorHasNoGameYet()
    {
        // Arrange
        Sut.Start();
        _emulator = new FakeEmulatorProcess();
        UiThread.TryWaitUntil(() => Sut.Connected, timeoutSeconds: 2).ShouldBeFalse();

        // Act
        _emulator.InsertGame();

        // Assert
        UiThread.TryWaitUntil(() => Sut.Connected).ShouldBeTrue();
    }

    [Test]
    public void Start_ShouldConnect_WhenThePartnerHasNoStatsYetInTheFirstScenes()
    {
        // Arrange: a new game, in which the player already walks around.
        Sut.Start();
        _emulator = new FakeEmulatorProcess();
        _emulator.WriteInt16(FakeEmulatorProcess.HP, 0);
        _emulator.WriteInt16(FakeEmulatorProcess.PLAYER, 0x576C);
        _emulator.WriteInt16(FakeEmulatorProcess.PLAYER + 2, unchecked((short)0x8015));

        // Act
        _emulator.InsertGame();

        // Assert
        UiThread.TryWaitUntil(() => Sut.Connected).ShouldBeTrue();
    }

    [Test]
    public void Connection_ShouldPollNewValuesAndWriteBack_WhenConnected()
    {
        // Arrange
        Connect();

        // Act
        _emulator!.WriteInt16(FakeEmulatorProcess.HP, 1234);
        Sut.ParameterStats.Offense = 300;

        // Assert
        UiThread.TryWaitUntil(() => Sut.ParameterStats.Hp == 1234).ShouldBeTrue();
        _emulator.ReadByte(FakeEmulatorProcess.OFFENSE).ShouldBe((byte)(300 & 0xFF));
        _emulator.ReadByte(FakeEmulatorProcess.OFFENSE + 1).ShouldBe((byte)(300 >> 8));
    }

    [Test]
    public void Connection_ShouldResetStatsAndReconnect_WhenEmulatorIsRestarted()
    {
        // Arrange
        Connect();

        // Act
        _emulator!.Dispose();
        UiThread.WaitUntil(() => !Sut.Connected && Sut.ParameterStats.Hp == 0, "the stats are reset");
        _emulator = new FakeEmulatorProcess().InsertGame();

        // Assert
        UiThread.TryWaitUntil(() => Sut.Connected).ShouldBeTrue();
        Sut.ParameterStats.Hp.ShouldBe((short)1000);
    }

    [Test]
    public void ReconnectRequest_ShouldRestoreConnection_WhenAlreadyConnected()
    {
        // Arrange
        Connect();
        int connectedSignals = 0;
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorConnectedObservable.Subscribe(connected => connectedSignals += connected ? 1 : 0);

        // Act - the subscription itself reports the current connection first
        EmulatorLinkEventHub.SignalEmulatorReconnectRequested();

        // Assert
        UiThread.TryWaitUntil(() => connectedSignals >= 2 && Sut.Connected).ShouldBeTrue();
    }

    [Test]
    public void Start_ShouldReportInvalidRomOnce_WhenGameIsNotTheUsVersion()
    {
        // Arrange
        int invalidRomReports = 0;
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorInvalidRomDetectedObservable.Subscribe(_ => invalidRomReports++);
        Sut.Start();
        _emulator = new FakeEmulatorProcess();
        _emulator.WriteInt16(FakeEmulatorProcess.HP, 0);
        _emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, 0xFF);

        // Act
        _emulator.InsertGame(isUsRom: false);

        // Assert
        UiThread.TryWaitUntil(() => invalidRomReports > 0).ShouldBeTrue();
        UiThread.TryWaitUntil(() => invalidRomReports > 1, timeoutSeconds: 3).ShouldBeFalse();
        Sut.Connected.ShouldBeFalse();
        Sut.Recruitment.Agumon.ShouldBeFalse();
    }

    [Test]
    public void Start_ShouldWaitQuietlyAndConnect_WhenGameIsStillLoadingAndHasNoSaveYet()
    {
        // Arrange
        int invalidRomReports = 0;
        bool waitsForSave = false;
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorInvalidRomDetectedObservable.Subscribe(_ => invalidRomReports++);
        using IDisposable waiting = EmulatorLinkEventHub.EmulatorWaitsForSaveObservable.Subscribe(isWaiting => waitsForSave = isWaiting);
        Sut.Start();
        _emulator = new FakeEmulatorProcess();
        _emulator.WriteInt16(FakeEmulatorProcess.HP, 0);

        // Act - the program loads from disc in parts, then the title screen stays open
        _emulator.InsertGame(isUsRom: false);
        UiThread.TryWaitUntil(() => waitsForSave, timeoutSeconds: 2).ShouldBeFalse();
        _emulator.WriteUsRomName();

        // Assert
        UiThread.TryWaitUntil(() => invalidRomReports > 0 || Sut.Connected, timeoutSeconds: 7).ShouldBeFalse();
        waitsForSave.ShouldBeTrue();

        _emulator.WriteInt16(FakeEmulatorProcess.HP, 1000);
        UiThread.TryWaitUntil(() => Sut.Connected && !waitsForSave).ShouldBeTrue();
    }

    [Test]
    public void Start_ShouldStillConnect_WhenNameIsMissingButStatsAreValid()
    {
        // Act
        Sut.Start();
        _emulator = new FakeEmulatorProcess().InsertGame(isUsRom: false);

        // Assert
        UiThread.TryWaitUntil(() => Sut.Connected).ShouldBeTrue();
    }

    [Test]
    public void Connection_ShouldWaitQuietlyAndRecover_WhenGameIsResetWhileConnected()
    {
        // Arrange
        Connect();
        int invalidRomReports = 0;
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorInvalidRomDetectedObservable.Subscribe(_ => invalidRomReports++);

        // Act & Assert
        _emulator!.WriteInt16(FakeEmulatorProcess.HP, 0);
        UiThread.WaitUntil(() => !Sut.Connected, "the lost stats are noticed");
        UiThread.TryWaitUntil(() => invalidRomReports > 0, timeoutSeconds: 6).ShouldBeFalse();

        _emulator.WriteInt16(FakeEmulatorProcess.HP, 1000);
        UiThread.TryWaitUntil(() => Sut.Connected).ShouldBeTrue();
    }

    [Test]
    public void ReconnectRequests_ShouldEndUpConnected_WhenRepeatedQuickly()
    {
        // Arrange
        Connect();

        // Act
        for (int i = 0; i < 20; i++)
        {
            EmulatorLinkEventHub.SignalEmulatorReconnectRequested();
            Thread.Sleep(i * 5);
        }

        // Assert
        UiThread.WaitUntil(() => Sut.Connected, "the emulator is connected");
        UiThread.TryWaitUntil(() => !Sut.Connected, timeoutSeconds: 2).ShouldBeFalse();
    }

    private void Connect()
    {
        Sut.Start();
        _emulator = new FakeEmulatorProcess().InsertGame();
        UiThread.WaitUntil(() => Sut.Connected, "the emulator is connected");
    }

    [Test]
    public void Connection_ShouldFollowTheChosenEmulator_WhenTheUserChangesIt()
    {
        // Arrange
        string name = UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName;
        Sut.Start();
        _emulator = new FakeEmulatorProcess().InsertGame();
        UiThread.WaitUntil(() => Sut.Connected, "the emulator is connected");

        // Act & Assert: the same name changes nothing, and one that is not open ends the connection.
        EmulatorLinkEventHub.SignalEmulatorProcessNameChanged(name);
        UiThread.TryWaitUntil(() => !Sut.Connected, timeoutSeconds: 1).ShouldBeFalse();

        EmulatorLinkEventHub.SignalEmulatorProcessNameChanged("AnotherEmulator");
        UiThread.WaitUntil(() => !Sut.Connected, "the other emulator is not found");

        EmulatorLinkEventHub.SignalEmulatorProcessNameChanged(name);
        UiThread.WaitUntil(() => Sut.Connected, "the emulator is connected again");
    }

    [Test]
    public void Connection_ShouldHaveReadEverything_WhenItIsReported()
    {
        // Arrange: the pages read their values as soon as they are told about the connection.
        _emulator = new FakeEmulatorProcess();
        _emulator.WriteByte(0x13848A, 12);
        _emulator.WriteByte(0x13D65C, 13);
        _emulator.WriteByte(0x13D474, 14);
        _emulator.WriteByte(0x13847E, 15);
        _emulator.WriteByte(0x155800, 1);
        _emulator.WriteByte(0x1BE00D, 1 << 1);
        _emulator.WriteByte(FakeEmulatorProcess.RECRUITMENT, 0xFF);
        _emulator.WriteByte(0x134FC4, 17);
        _emulator.WriteByte(0x1384AA, 18);
        _emulator.WriteByte(0x134EBC, 19);
        _emulator.WriteByte(0x1BE09C, 20);
        _emulator.WriteByte(0x150C3C, 1);
        _emulator.WriteByte(0x150C3D, 1);
        object[] values = [];
        HashSet<string?> told = [];
        Sut.PropertyChanged += Tell;
        using IDisposable subscription = EmulatorLinkEventHub.EmulatorConnectedObservable.Where(isConnected => isConnected).Take(1).Subscribe(_ => values =
        [
            Sut.ConditionStats.Happiness, Sut.CombatStats.PoisonTimer, Sut.InventoryStats.GetItemType(0), Sut.CareStats.VirusBar, Sut.TechniqueStats.FireTower, Sut.HistoricEvolutions.IsHistoricEvolution(DigimonName.Botamon),
            Sut.Recruitment.Agumon, Sut.Tamer.MeritPoints, Sut.Technical.AgeInDays, Sut.WorldTime.Hour, Sut.ScreenDigimon.Hour, Sut.ItemSpawns.Screen != null, Sut.ScreenMap.Picture != ScreenPicture.Empty,
            Sut.GameProgress.Progress.Partner != null
        ]);

        // Act
        Sut.Start();
        _emulator.InsertGame();
        UiThread.WaitUntil(() => values.Length > 0, "the emulator is connected");

        // Assert
        values.Select(Convert.ToInt32).ShouldBe([12, 13, 14, 15, 1, 1, 1, 17, 18, 19, 20, 1, 1, 1]);
        UiThread.WaitUntil(() => told.Contains(nameof(Sut.Connected)), "the reader tells about the connection");
        Sut.PropertyChanged -= Tell;

        void Tell(object? sender, System.ComponentModel.PropertyChangedEventArgs e) => told.Add(e.PropertyName);
    }

    [Test]
    public void Start_ShouldNoLongerWaitForASave_WhenTheEmulatorIsClosed()
    {
        // Arrange
        bool waitsForSave = false;
        using IDisposable waiting = EmulatorLinkEventHub.EmulatorWaitsForSaveObservable.Subscribe(isWaiting => waitsForSave = isWaiting);
        Sut.Start();
        _emulator = new FakeEmulatorProcess();
        _emulator.WriteInt16(FakeEmulatorProcess.HP, 0);
        _emulator.InsertGame();
        UiThread.WaitUntil(() => waitsForSave, "the game is found");

        // Act
        _emulator.Dispose();
        _emulator = null;

        // Assert
        UiThread.TryWaitUntil(() => !waitsForSave).ShouldBeTrue();
    }
}