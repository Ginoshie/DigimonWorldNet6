using System.Text;

namespace MemoryAccess.Disc;

/// <summary>
/// Reads files from an image of a PlayStation disc. Only opens the image while it reads, so the user can still replace it.
/// </summary>
public sealed class DiscImage
{
    private const int SECTOR_DATA_SIZE = 2048;
    private const int RAW_SECTOR_SIZE = 2352;
    private const int RAW_SECTOR_HEADER_SIZE = 24;

    private const int VOLUME_SECTOR = 16;
    private const int ROOT_FOLDER_INDEX = 156;

    // The parts of an entry of a folder.
    private const int ENTRY_SECTOR_INDEX = 2;
    private const int ENTRY_SIZE_INDEX = 10;
    private const int ENTRY_FLAGS_INDEX = 25;
    private const int ENTRY_NAME_LENGTH_INDEX = 32;
    private const int ENTRY_NAME_INDEX = 33;
    private const int IS_FOLDER = 2;

    private readonly string _path;
    private readonly int _sectorSize;
    private readonly int _sectorHeaderSize;
    private readonly Dictionary<string, (int Sector, int Size)> _files = new(StringComparer.OrdinalIgnoreCase);

    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="InvalidDataException">The file is not an image of a disc.</exception>
    public DiscImage(string path)
    {
        _path = path;

        using Stream stream = OpenFile(_path);

        // An image has only the data, or whole sectors as they are on the disc.
        (_sectorSize, _sectorHeaderSize) = new[] { (SECTOR_DATA_SIZE, 0), (RAW_SECTOR_SIZE, RAW_SECTOR_HEADER_SIZE) }
            .FirstOrDefault(format => IsVolume(stream, format.Item1, format.Item2));

        if (_sectorSize == 0)
        {
            throw new InvalidDataException("This file is not an image of a disc.");
        }

        byte[] volume = ReadSectors(stream, VOLUME_SECTOR, SECTOR_DATA_SIZE);
        ReadFolder(stream, BitConverter.ToInt32(volume, ROOT_FOLDER_INDEX + ENTRY_SECTOR_INDEX), BitConverter.ToInt32(volume, ROOT_FOLDER_INDEX + ENTRY_SIZE_INDEX), []);
    }

    /// <summary>Opens a file that can be read from any place. Android has files without a path.</summary>
    public static Func<string, Stream> OpenFile { get; set; } = path => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <param name="name">The name without its folder. The names on the disc of the game are unique.</param>
    public bool Contains(string name) => _files.ContainsKey(name);

    /// <param name="start">The first letters of the name.</param>
    public bool HasFileOf(string start) => _files.Keys.Any(name => name.StartsWith(start, StringComparison.OrdinalIgnoreCase));

    /// <exception cref="IOException">The file cannot be read.</exception>
    public byte[] Read(string name)
    {
        (int sector, int size) = _files[name];
        using Stream stream = OpenFile(_path);

        return ReadSectors(stream, sector, size);
    }

    private static bool IsVolume(Stream stream, int sectorSize, int sectorHeaderSize)
    {
        byte[] name = new byte[5];
        stream.Position = (long)VOLUME_SECTOR * sectorSize + sectorHeaderSize + 1;

        return stream.ReadAtLeast(name, name.Length, false) == name.Length && name.AsSpan().SequenceEqual("CD001"u8);
    }

    /// <param name="folders">The sectors of the ones that are already read. In a damaged image a folder can be inside itself.</param>
    private void ReadFolder(Stream stream, int sector, int size, HashSet<int> folders)
    {
        if (!folders.Add(sector))
        {
            return;
        }

        byte[] folder = ReadSectors(stream, sector, size);

        for (int start = 0; start < folder.Length; start += SECTOR_DATA_SIZE)
        {
            // An entry never goes on in the next sector, so the rest of this one is empty.
            for (int entry = start; entry < Math.Min(start + SECTOR_DATA_SIZE, folder.Length) && folder[entry] != 0; entry += folder[entry])
            {
                string name = Encoding.ASCII.GetString(folder, entry + ENTRY_NAME_INDEX, folder[entry + ENTRY_NAME_LENGTH_INDEX]);

                // The folder itself and the one it is in.
                if (name is "\0" or "\u0001")
                {
                    continue;
                }

                int entrySector = BitConverter.ToInt32(folder, entry + ENTRY_SECTOR_INDEX);
                int entrySize = BitConverter.ToInt32(folder, entry + ENTRY_SIZE_INDEX);

                if ((folder[entry + ENTRY_FLAGS_INDEX] & IS_FOLDER) != 0)
                {
                    ReadFolder(stream, entrySector, entrySize, folders);
                } else
                {
                    _files[name.Split(';')[0]] = (entrySector, entrySize);
                }
            }
        }
    }

    private byte[] ReadSectors(Stream stream, int sector, int size)
    {
        if (sector < 0 || size < 0 || (long)sector * _sectorSize + size > stream.Length)
        {
            throw new EndOfStreamException("The image does not have this part.");
        }

        if (size == 0)
        {
            return [];
        }

        // All sectors at once, because many small reads are slow on Android.
        int lastSector = (size - 1) / SECTOR_DATA_SIZE;
        byte[] sectors = new byte[lastSector * _sectorSize + size - lastSector * SECTOR_DATA_SIZE];
        stream.Position = (long)sector * _sectorSize + _sectorHeaderSize;
        stream.ReadExactly(sectors);

        if (_sectorSize == SECTOR_DATA_SIZE)
        {
            return sectors;
        }

        byte[] data = new byte[size];

        for (int i = 0; i <= lastSector; i++)
        {
            int position = i * SECTOR_DATA_SIZE;
            sectors.AsSpan(i * _sectorSize, Math.Min(SECTOR_DATA_SIZE, size - position)).CopyTo(data.AsSpan(position));
        }

        return data;
    }
}