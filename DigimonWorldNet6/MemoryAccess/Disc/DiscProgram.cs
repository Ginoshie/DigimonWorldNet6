using MemoryAccess.Core;

namespace MemoryAccess.Disc;

/// <summary>
/// The program of the game as it is on the disc, at the addresses it has once the game has started. Lets the tables in it be read in the same way as from the emulator.
/// </summary>
/// <remarks>Use it with <see cref="PsxRam.WithoutEmulator"/>.</remarks>
public sealed class DiscProgram(byte[] file) : ProcessMemory
{
    private const int HEADER_SIZE = 0x800;
    private const int ADDRESS_INDEX = 0x18;
    private const int ADDRESS_MASK = 0x001FFFFF;

    private readonly int _address = BitConverter.ToInt32(file, ADDRESS_INDEX) & ADDRESS_MASK;

    public override byte ReadByte(IntPtr addr) => ReadBytes(addr, 1)[0];

    /// <returns>Zeros for everything that is not in the program.</returns>
    public override byte[] ReadBytes(IntPtr addr, int length)
    {
        byte[] bytes = new byte[length];
        int start = (int)addr - _address + HEADER_SIZE;

        if (start >= HEADER_SIZE && start < file.Length)
        {
            Array.Copy(file, start, bytes, 0, Math.Min(length, file.Length - start));
        }

        return bytes;
    }

    public override short ReadInt16(IntPtr addr) => BitConverter.ToInt16(ReadBytes(addr, 2));

    public override int ReadInt32(IntPtr addr) => BitConverter.ToInt32(ReadBytes(addr, 4));
}