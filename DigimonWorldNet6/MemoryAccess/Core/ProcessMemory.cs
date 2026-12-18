using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MemoryAccess.Core;

public class ProcessMemory
{
    protected ProcessMemory()
    {
    }

    public ProcessMemory(Process process)
    {
        Handle = OpenProcess(0x1F0FFF, false, process.Id);
        if (Handle == IntPtr.Zero)
        {
            throw new Exception("Failed to open process");
        }
    }

    public IntPtr Handle { get; }

    public static ProcessMemory Empty { get; } = new EmptyProcessMemory();

    public virtual byte ReadByte(IntPtr addr)
    {
        byte[] buf = new byte[1];
        ReadProcessMemory(Handle, addr, buf, buf.Length, out _);
        return buf[0];
    }

    public virtual byte[] ReadBytes(IntPtr addr, int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        byte[] buffer = new byte[length];

        ReadProcessMemory(Handle, addr, buffer, length, out _);

        return buffer;
    }

    public virtual short ReadInt16(IntPtr addr)
    {
        byte[] buf = new byte[2];
        ReadProcessMemory(Handle, addr, buf, buf.Length, out _);
        return BitConverter.ToInt16(buf);
    }

    public virtual int ReadInt32(IntPtr addr)
    {
        byte[] buf = new byte[4];
        ReadProcessMemory(Handle, addr, buf, buf.Length, out _);
        return BitConverter.ToInt32(buf);
    }

    public virtual void WriteByte(IntPtr addr, byte value)
    {
        byte[] buf = [value];
        WriteProcessMemory(Handle, addr, buf, buf.Length, out _);
    }

    public virtual void WriteInt16(IntPtr addr, short value)
    {
        byte[] buf = BitConverter.GetBytes(value);
        WriteProcessMemory(Handle, addr, buf, buf.Length, out _);
    }

    public virtual void WriteInt32(IntPtr addr, long value)
    {
        byte[] buf = BitConverter.GetBytes(unchecked((int)value));
        WriteProcessMemory(Handle, addr, buf, buf.Length, out _);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(
        IntPtr hProcess,
        IntPtr lpBaseAddress,
        [Out] byte[] lpBuffer,
        int dwSize,
        out int lpNumberOfBytesRead
    );

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteProcessMemory(
        IntPtr hProcess,
        IntPtr lpBaseAddress,
        [In] byte[] lpBuffer,
        int dwSize,
        out int lpNumberOfBytesWritten
    );

    private class EmptyProcessMemory : ProcessMemory
    {
        public override byte ReadByte(IntPtr addr) => 0;
        public override short ReadInt16(IntPtr addr) => 0;
        public override int ReadInt32(IntPtr addr) => 0;

        public override byte[] ReadBytes(IntPtr addr, int length) => new byte[length];

        public override void WriteByte(IntPtr addr, byte value)
        {
        }

        public override void WriteInt16(IntPtr addr, short value)
        {
        }

        public override void WriteInt32(IntPtr addr, long value)
        {
        }
    }
}