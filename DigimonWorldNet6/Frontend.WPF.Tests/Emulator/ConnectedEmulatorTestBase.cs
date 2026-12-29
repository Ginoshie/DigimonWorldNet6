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

    /// <summary>A picture of one part, seen from straight above, with one pixel per tile.</summary>
    protected void WriteMap()
    {
        Emulator.WriteInt16(0x136F84, 4096);
        Emulator.WriteInt16(0x136F84 + 10, -4096);
        Emulator.WriteInt16(0x136F84 + 28, 1000);
        Emulator.WriteInt16(0x134ED4, 10);
        Write(0x150C70, [8, 0, 1, 0x80]);
        Write(0x14F084, [8, 0, 2, 0x80]);
        Emulator.WriteByte(0x150C3C, 1);
        Emulator.WriteByte(0x150C3D, 1);
        Write(0x10000, [1, 0, 1, 0, 3]);
    }

    protected void WriteDigimon(int character, byte model, short x, byte digimon = 74)
    {
        Write(character, [digimon, 0, 0, 0, 0, 0, model, 0]);
        Emulator.WriteByte(character + 0x34, 1);
        Emulator.WriteInt16((model << 16) + 0x78, x);
    }

    protected void WriteGroundItem(int slot, byte item) => Emulator.WriteByte(0x13D4E8 + slot * 16, item);

    protected void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            Emulator.WriteByte(offset++, value);
        }
    }
}