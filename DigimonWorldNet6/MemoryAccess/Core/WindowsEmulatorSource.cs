using System.Diagnostics;

namespace MemoryAccess.Core;

/// <summary>An emulator that runs as a program on Windows, like DuckStation.</summary>
public sealed class WindowsEmulatorSource(string processName) : EmulatorSource
{
    public string ProcessName { get; } = processName;

    public override object? Find() => Process.GetProcessesByName(ProcessName).FirstOrDefault(process => !process.HasExited)?.Id;

    public override (ProcessMemory Memory, PsxRam Ram) Open(object emulator)
    {
        ProcessMemory memory = new(Process.GetProcessById((int)emulator));

        return (memory, new PsxRam(memory));
    }
}