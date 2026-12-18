using System.Runtime.CompilerServices;
using MemoryAccess.Core;

namespace Frontend.WPF.Tests.MemoryValues;

/// <summary>
/// In-memory stand-in for the emulator's RAM, so readers can be tested without DuckStation.
/// </summary>
public sealed class FakeRam : ProcessMemory
{
    private readonly Dictionary<IntPtr, byte> _bytes = [];

    // PsxRam's constructor scans a live process; an uninitialized instance has base 0, so addresses equal offsets.
    public static PsxRam Psx { get; } = (PsxRam)RuntimeHelpers.GetUninitializedObject(typeof(PsxRam));

    public override byte ReadByte(IntPtr addr) => _bytes.GetValueOrDefault(addr);

    public override byte[] ReadBytes(IntPtr addr, int length) => Enumerable.Range(0, length).Select(i => ReadByte(addr + i)).ToArray();

    public override short ReadInt16(IntPtr addr) => BitConverter.ToInt16(ReadBytes(addr, 2));

    public override int ReadInt32(IntPtr addr) => BitConverter.ToInt32(ReadBytes(addr, 4));

    public override void WriteByte(IntPtr addr, byte value) => _bytes[addr] = value;

    public override void WriteInt16(IntPtr addr, short value) => WriteBytes(addr, BitConverter.GetBytes(value));

    public override void WriteInt32(IntPtr addr, long value) => WriteBytes(addr, BitConverter.GetBytes(unchecked((int)value)));

    private void WriteBytes(IntPtr addr, byte[] bytes)
    {
        for (int i = 0; i < bytes.Length; i++)
        {
            _bytes[addr + i] = bytes[i];
        }
    }
}