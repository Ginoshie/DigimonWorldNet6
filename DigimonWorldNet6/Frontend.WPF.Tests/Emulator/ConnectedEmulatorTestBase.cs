using Domain;
using MemoryAccess;
using NUnit.Framework;

namespace Frontend.WPF.Tests.Emulator;

/// <summary>
/// Runs a fixture against the real memory reader, connected to one fake emulator.
/// </summary>
[Apartment(ApartmentState.STA)]
public abstract class ConnectedEmulatorTestBase
{
    protected static LiveMemoryReader Reader => LiveMemoryReader.Instance;

    protected FakeEmulatorProcess Emulator { get; private set; } = null!;

    [OneTimeSetUp]
    public void ConnectEmulator()
    {
        Session.HistoricEvolutions.Clear();
        Reader.Start();
        Emulator = new FakeEmulatorProcess().InsertGame();
        UiThread.WaitUntil(() => Reader.Connected, "the emulator is connected");
    }

    [OneTimeTearDown]
    public void DisconnectEmulator()
    {
        Emulator.Dispose();
        UiThread.WaitUntil(() => !Reader.Connected, "the emulator is disconnected");
    }

    [SetUp]
    public void InitializeUiThread() => UiThread.Initialize();

    [TearDown]
    public void ResetUiThread() => SynchronizationContext.SetSynchronizationContext(null);
}