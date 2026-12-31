using System.Text;

namespace Frontend.WPF.Tests.DigiRadar;

/// <summary>
/// A small disc image with three screens. The first one has Digimon and an item, the others are empty. The second one is behind the door on the right of the first one.
/// </summary>
public sealed class FakeDisc : IDisposable
{
    public const byte FIRST_SCREEN = 1;

    public const byte AGUMON = 3;
    public const int AGUMON_TRIGGER = 200 + AGUMON;
    public const byte CITY_SCREEN = 168;
    public const byte BETAMON = 4;
    public const int BETAMON_TRIGGER = 200 + BETAMON;
    private const byte INTRO_TRIGGER = 54;
    public const byte GOBURIMON = 70;
    public const byte WEEDMON = 71;

    private const int SECTOR_SIZE = 2048;
    private const int ROOT_SECTOR = 18;
    private const int FOLDER_SECTOR = 19;
    private const int FIRST_FILE_SECTOR = 20;

    private const int PROGRAM_ADDRESS = 0x90800;
    private const int PROGRAM_HEADER_SIZE = 0x800;
    private const byte SPIT_FIRE = 2;

    /// <param name="isRaw">Whether it has whole sectors, like a .bin file.</param>
    /// <param name="programName">Every region of the game has another name for its program.</param>
    /// <param name="digimon62">Vice and its patches have other Digimon in the places 62 and 63.</param>
    /// <param name="hasVersions">Whether the second screen is another version of the first one.</param>
    /// <param name="staysAtNight">Whether Goburimon is also on the first screen at night, once Agumon has joined.</param>
    /// <param name="isInCity">Whether the first screen is in the city, with Betamon in the place of Weedmon.</param>
    public FakeDisc(bool isRaw = true, string programName = "SLUS_010.32", string digimon62 = "WereGarurumon", string digimon63 = "Panjyamon", bool hasVersions = false, bool staysAtNight = false, bool isInCity = false)
    {
        string[] screens = hasVersions ? ["ONE1A", "ONE1B", "THREE"] : ["ONE", "TWO", "THREE"];
        (string Name, byte[] Data)[] files =
        [
            (programName, CreateProgram(digimon62, digimon63, screens, isInCity)),
            ("DG.SCN", CreateScreenScripts()),
            ("MAPHEAD.SCN", CreateDigimonScript(staysAtNight, isInCity)),
            .. screens.SelectMany(name => new[] { ($"{name}.MAP", CreateScreen(Array.IndexOf(screens, name))), ($"{name}.TFS", CreatePicture()) })
        ];

        File.WriteAllBytes(Path, isRaw ? AddSectorHeaders(CreateImage(files)) : CreateImage(files));
    }

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"dw1 tool {Guid.NewGuid()}.bin");

    public void Dispose() => File.Delete(Path);

    /// <summary>For what the options do not have. Only for a file without the headers of the sectors.</summary>
    public static void Change(string path, byte[] bytes, byte[] replacement)
    {
        byte[] image = File.ReadAllBytes(path);
        int index = image.AsSpan().IndexOf(bytes);

        if (index < 0)
        {
            throw new ArgumentException("The file does not have these bytes.", nameof(bytes));
        }

        replacement.CopyTo(image, index);
        File.WriteAllBytes(path, image);
    }

    /// <summary>The program is in the main folder, and the rest in a folder of its own.</summary>
    private static byte[] CreateImage(IReadOnlyList<(string Name, byte[] Data)> files)
    {
        List<byte> data = [];
        List<byte[]> entries = [];

        foreach ((string name, byte[] file) in files)
        {
            entries.Add(CreateEntry(name + ";1", FIRST_FILE_SECTOR + data.Count / SECTOR_SIZE, file.Length, false));
            data.AddRange(file);
            data.AddRange(new byte[(SECTOR_SIZE - data.Count % SECTOR_SIZE) % SECTOR_SIZE]);
        }

        byte[] image = new byte[FIRST_FILE_SECTOR * SECTOR_SIZE + data.Count];
        "CD001"u8.CopyTo(image.AsSpan(16 * SECTOR_SIZE + 1));
        CreateEntry("\0", ROOT_SECTOR, SECTOR_SIZE, true).CopyTo(image, 16 * SECTOR_SIZE + 156);
        byte[][] self = [CreateEntry("\0", ROOT_SECTOR, SECTOR_SIZE, true), CreateEntry("\u0001", ROOT_SECTOR, SECTOR_SIZE, true)];
        self.Append(CreateEntry("MAP", FOLDER_SECTOR, SECTOR_SIZE, true)).Append(entries[0]).SelectMany(entry => entry).ToArray().CopyTo(image, ROOT_SECTOR * SECTOR_SIZE);
        self.Concat(entries.Skip(1)).SelectMany(entry => entry).ToArray().CopyTo(image, FOLDER_SECTOR * SECTOR_SIZE);
        data.CopyTo(image, FIRST_FILE_SECTOR * SECTOR_SIZE);

        return image;
    }

    private static byte[] CreateEntry(string name, int sector, int size, bool isFolder)
    {
        byte[] entry = new byte[(33 + name.Length + 1) / 2 * 2];
        entry[0] = (byte)entry.Length;
        BitConverter.GetBytes(sector).CopyTo(entry, 2);
        BitConverter.GetBytes(size).CopyTo(entry, 10);
        entry[25] = (byte)(isFolder ? 2 : 0);
        entry[32] = (byte)name.Length;
        Encoding.ASCII.GetBytes(name).CopyTo(entry, 33);

        return entry;
    }

    private static byte[] AddSectorHeaders(byte[] image) => image.Chunk(SECTOR_SIZE).SelectMany(sector => new byte[24].Concat(sector).Concat(new byte[280])).ToArray();

    private static byte[] CreateProgram(string digimon62, string digimon63, IReadOnlyList<string> screens, bool isInCity)
    {
        byte[] program = new byte[0x12F000 - PROGRAM_ADDRESS + PROGRAM_HEADER_SIZE];
        BitConverter.GetBytes(0x80000000 | PROGRAM_ADDRESS).CopyTo(program, 0x18);

        foreach ((string name, int screen) in screens.Prepend("").Select((name, screen) => (name, screen)))
        {
            Write(0x1292D4 + (isInCity && screen == FIRST_SCREEN ? CITY_SCREEN : screen) * 16, name);
            program[ToIndex(0x1292D4 + screen * 16 + 15)] = (byte)(screen == 3 ? 1 : 0);
        }

        WriteText(0x1291BC, 0x129000, "Forest");
        WriteText(0x1291BC + 4, 0x129020, "Canyon");
        WriteText(0x126054 + SPIT_FIRE * 4, 0x124C00, "Spit Fire");
        Write(0x1269DC + 40 * 32, "Steak");

        foreach ((byte digimon, string name) in new[] { (AGUMON, "Agumon"), (GOBURIMON, "Goburimon"), (WEEDMON, isInCity ? "Betamon" : "Weedmon"), (BETAMON, "Betamon"), ((byte)62, digimon62), ((byte)63, digimon63) })
        {
            Write(0x12CEB4 + digimon * 52, name);
            program[ToIndex(0x12CEB4 + digimon * 52 + 35)] = SPIT_FIRE;
        }

        return program;

        void WriteText(int pointer, int offset, string text)
        {
            BitConverter.GetBytes(0x80000000 | offset).AsSpan(0, 4).CopyTo(program.AsSpan(ToIndex(pointer)));
            Write(offset, text);
        }

        void Write(int offset, string text) => Encoding.ASCII.GetBytes(text).CopyTo(program, ToIndex(offset));

        static int ToIndex(int offset) => offset - PROGRAM_ADDRESS + PROGRAM_HEADER_SIZE;
    }

    /// <summary>On the first screen is always a steak, and Agumon joins the city there.</summary>
    private static byte[] CreateScreenScripts()
    {
        byte[] first = [0, 0, 0xFE, 0, 14, 0, 1, 0, 22, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x74, 40, 1, 0, 1, 0, 0xFE, 0, 0x1C, 0, AGUMON_TRIGGER, 0, 0xFE, 0];
        // The section of the second door goes back to the first screen too.
        byte[] second = [0, 0, 52, 0, 8, 0, 0xFF, 0xFF, 0x4B, FIRST_SCREEN, 0, 0xFF, 0xFE, 0];
        byte[] other = [0, 0, 0xFF, 0xFF];
        int[] starts = [20, 20, 20 + first.Length, 20 + first.Length + second.Length, 0];

        return [.. starts.SelectMany(BitConverter.GetBytes), .. first, .. second, .. other];
    }

    /// <summary>On the first screen are Goburimon from 7:00 to 19:00, Weedmon at night, and always Agumon. On the second one is Agumon until the intro is over.</summary>
    private static byte[] CreateDigimonScript(bool staysAtNight, bool isInCity)
    {
        byte[] night = staysAtNight ? [0x19, 0, 0x00, 0, AGUMON_TRIGGER, 0, 0x18, 0, 66, 0, 0x19, 0, 0x47, GOBURIMON, 0, 1] : [];
        byte added = (byte)night.Length;
        byte first = isInCity ? CITY_SCREEN : FIRST_SCREEN;

        return
        [
            0, 0, first, 0, 18, 0, 2, 0, (byte)(60 + added), 0, 3, 0, (byte)(84 + added), 0, 0xFF, 0xFF, 0xFF, 0xFF,
            0xFB, 0, 1, 0, 0, 0,
            0x25, 105, 0x19, 0, 0x0A, 0, 107, 7, 0x8D, 0, 107, 19, 0x18, 0, 50, 0, 0x19, 0,
            0x47, GOBURIMON, 0, 1, 0x16, 0, (byte)(54 + added), 0,
            .. night,
            0x47, WEEDMON, 1, 1,
            0x47, AGUMON, 2, 0, 0xFE, 0,
            0xFB, 0, 2, 0, 0, 0,
            0x19, 0, 0x00, 0, INTRO_TRIGGER, 0, 0x10, 0, (byte)(82 + added), 0, 0x19, 0,
            0x47, AGUMON, 0, 0, 0xFE, 0,
            0xFB, 0, 3, 0, 0, 0, 0xFE, 0
        ];
    }

    private static byte[] CreateScreen(int index)
    {
        bool hasDigimon = index == 0;
        const int SETUP = 12;
        const int DOORS = SETUP + 160;
        List<byte> digimon = hasDigimon
            ?
            [
                .. CreateDigimon(GOBURIMON, 0, 0, 3, 100, (500, 0), (500, 500)),
                .. CreateDigimon(WEEDMON, 500, 0, 2, 100),
                .. CreateDigimon(AGUMON, -500, 0, 1, 0, (-500, 0), (-450, 0))
            ]
            : [];
        byte[] file = new byte[DOORS + 122 + digimon.Count + 4];

        WriteInts(0, SETUP, DOORS, file.Length - 4);
        // The camera looks down at the middle of the screen from the front.
        WriteInts(SETUP, 0, -1000, -1000, 0, 0, 0);
        WriteInts(SETUP + 27 * 4, 500);
        WriteInts(SETUP + 36 * 4, 2, 1, 0, 1);
        // The only door of the first screen is on the right, and the one of the second screen on the left.
        Enumerable.Repeat((byte)0xFF, 40).ToArray().CopyTo(file, DOORS + 80);

        if (index < 2)
        {
            BitConverter.GetBytes((short)(index == 0 ? 400 : -400)).CopyTo(file, DOORS);
            BitConverter.GetBytes((short)(index == 0 ? 2 : FIRST_SCREEN)).CopyTo(file, DOORS + 80);
            BitConverter.GetBytes((short)0).CopyTo(file, DOORS + 100);
        }

        file[DOORS + 120] = (byte)(hasDigimon ? 3 : 0);
        digimon.CopyTo(file, DOORS + 122);

        return file;

        void WriteInts(int position, params int[] values) => values.SelectMany(BitConverter.GetBytes).ToArray().CopyTo(file, position);
    }

    private static byte[] CreateDigimon(byte digimon, short x, short z, short behavior, short range, params (short X, short Z)[] route)
    {
        byte[] entry = new byte[84 + route.Length * 6];
        Write(0, digimon, behavior, x, 0, z);
        Write(16, range);
        Write(44, 46, 255, 255, 255);
        Write(66, (short)route.Length);

        foreach ((int step, (short pointX, short pointZ)) in route.Index())
        {
            Write(68 + step * 2, 1);
            Write(84 + step * 6, pointX, 0, pointZ);
        }

        return entry;

        void Write(int position, params short[] values) => values.SelectMany(BitConverter.GetBytes).ToArray().CopyTo(entry, position);
    }

    /// <summary>The left half is red, and the right half blue.</summary>
    private static byte[] CreatePicture()
    {
        byte[] palette = new byte[512];
        BitConverter.GetBytes((short)0x001F).CopyTo(palette, 2);
        BitConverter.GetBytes((short)0x7C00).CopyTo(palette, 4);

        return [0, 0, 0, 0, 1, 0, 0, 0, .. palette, 0, 0, 0, 0, .. Enumerable.Repeat((byte)1, 128 * 128), 0, 0, 0, 0, .. Enumerable.Repeat((byte)2, 128 * 128)];
    }
}