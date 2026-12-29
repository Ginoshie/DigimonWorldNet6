using System.Globalization;
using System.Runtime.InteropServices;

// Test helper: a process holding a PSX-sized RAM block, so the real attach/scan/read/write code can run without DuckStation.
// Commands on stdin: "write <hex offset> <byte>", "read <hex offset>", "insert" (writes the game signature), "open <path>" (keeps the file open, like the disc image), "close". Exits when stdin closes.
const int RAM_SIZE = 0x200000;
const int SIGNATURE_OFFSET = 0x90800;

const int PAGE_SIZE = 0x1000;

// Like in DuckStation, the RAM starts at a page boundary, and a leftover copy of the game at an odd address comes before it.
IntPtr block = Marshal.AllocHGlobal(RAM_SIZE + 2 * PAGE_SIZE);
IntPtr ram = (block / PAGE_SIZE + 2) * PAGE_SIZE;
IntPtr leftoverSignature = ram - PAGE_SIZE + 3;

for (int i = 0; i < RAM_SIZE; i++)
{
    Marshal.WriteByte(ram, i, 0);
}

FileStream? disc = null;

Console.WriteLine("ready");

while (Console.ReadLine() is { } line)
{
    string[] parts = line.Split(' ');

    switch (parts[0])
    {
        case "write":
            Marshal.WriteByte(ram, int.Parse(parts[1], NumberStyles.HexNumber), byte.Parse(parts[2]));
            Console.WriteLine("ok");
            break;
        case "read":
            Console.WriteLine(Marshal.ReadByte(ram, int.Parse(parts[1], NumberStyles.HexNumber)));
            break;
        case "open":
            disc?.Dispose();
            disc = new FileStream(line["open ".Length..], FileMode.Open, FileAccess.Read);
            Console.WriteLine("ok");
            break;
        case "close":
            disc?.Dispose();
            Console.WriteLine("ok");
            break;
        case "insert":
            WriteSignature(leftoverSignature);
            WriteSignature(ram + SIGNATURE_OFFSET);
            Console.WriteLine("ok");
            break;
    }
}

// Written piecewise, so the complete signature does not exist anywhere else in this process.
void WriteSignature(IntPtr start)
{
    byte[] functionNumbers = [0x44, 0x49, 0x70, 0x72];

    for (int i = 0; i < functionNumbers.Length; i++)
    {
        IntPtr address = start + i * 16;
        Marshal.WriteInt32(address, 0x240A00A0);
        Marshal.WriteInt32(address + 4, 0x01400008);
        Marshal.WriteInt32(address + 8, 0x24090000 | functionNumbers[i]);
        Marshal.WriteInt32(address + 12, 0);
    }
}