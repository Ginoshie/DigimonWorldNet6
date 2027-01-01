using System.Diagnostics;

namespace Frontend.WPF.Tests.Emulator;

/// <summary>
/// Starts and controls the FakeEmulator helper process.
/// </summary>
public sealed class FakeEmulatorProcess : IDisposable
{
    public const string PROCESS_NAME = "FakeEmulator";

    public const int RECRUITMENT = 0x001BDFE6;
    public const int DIGIMON_TYPE = 0x001557A8;
    public const int OFFENSE = 0x001557E0;
    public const int HP = 0x001557F0;
    public const int SLEEPY_HOUR = 0x00138464;
    public const int WAKE_UP_HOUR = 0x00138468;
    public const int PLAYER = 0x0012F344;
    public const int AGUMON_NAME = 0x0012CF50;

    private readonly Process _process;

    public FakeEmulatorProcess()
    {
        _process = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, $"{PROCESS_NAME}.exe"))
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        })!;

        _process.StandardOutput.ReadLine();

        WriteInt16(HP, 1000);
        WriteInt16(HP + 2, 900);
        WriteInt16(OFFENSE, 101);
        WriteInt16(OFFENSE + 2, 102);
        WriteInt16(OFFENSE + 4, 103);
        WriteInt16(OFFENSE + 6, 104);
        WriteByte(DIGIMON_TYPE, 3);
        WriteInt16(SLEEPY_HOUR, 19);
        WriteInt16(WAKE_UP_HOUR, 4);
    }

    /// <summary>Makes the game recognizable. Until then, attaching fails like it does for an emulator without a game.</summary>
    public FakeEmulatorProcess InsertGame(bool isUsRom = true)
    {
        if (isUsRom)
        {
            WriteUsRomName();
        }

        Send("insert");

        return this;
    }

    public void WriteUsRomName()
    {
        byte[] name = "Agumon"u8.ToArray();

        for (int i = 0; i < name.Length; i++)
        {
            WriteByte(AGUMON_NAME + i, name[i]);
        }
    }

    public void OpenDisc(string path) => Send($"open {path}");

    public void CloseDisc() => Send("close");

    public void WriteByte(int offset, byte value) => Send($"write {offset:X} {value}");

    public void WriteInt16(int offset, short value)
    {
        WriteByte(offset, (byte)value);
        WriteByte(offset + 1, (byte)(value >> 8));
    }

    public byte ReadByte(int offset) => byte.Parse(Send($"read {offset:X}"));

    public void Dispose()
    {
        _process.Kill();
        _process.WaitForExit();
    }

    private string Send(string command)
    {
        _process.StandardInput.WriteLine(command);

        return _process.StandardOutput.ReadLine()!;
    }
}