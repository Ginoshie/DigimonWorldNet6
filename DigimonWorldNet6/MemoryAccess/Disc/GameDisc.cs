using MemoryAccess.Core;
using MemoryAccess.MemoryValues.Evolution;
using MemoryAccess.MemoryValues.World;
using Shared.Enums;

namespace MemoryAccess.Disc;

/// <summary>
/// The game as it is on the disc of the player, with every screen. The emulator only has the screen the player is on.
/// </summary>
public sealed class GameDisc
{
    private const int HOURS_PER_DAY = 24;

    private const string DAMAGED = "This file is damaged.";

    private const string PROGRAM_FILE = "SLUS_010.32";

    // The first letters of the name of the program in the other regions.
    private const string PAL_PROGRAM = "SLES";
    private const string JAPANESE_PROGRAM = "SLPS";

    // Every version of the game has this script. The PAL version has one for each language, with a number in the name.
    private const string DIGIMON_SCRIPT_START = "MAPHEAD";

    private const string SCREEN_SCRIPTS_FILE = "DG.SCN";
    private const string DIGIMON_SCRIPT_FILE = "MAPHEAD.SCN";
    private const string SCREEN_EXTENSION = ".MAP";
    private const string PICTURE_EXTENSION = ".TFS";

    // The section of a screen in the script with the Digimon starts with this command, which has the number of the script of the screen.
    private const byte START_OF_SCREEN = 0xFB;

    // The file with the picture: 4 bytes, the number of palettes, the palettes, and the parts with 4 bytes before each of them.
    private const int PALETTE_COUNT_INDEX = 4;
    private const int PALETTES_INDEX = 8;
    private const int PART_HEADER_SIZE = 4;

    // The section of the script that runs when the player walks into the first door. The next ones are for the other doors.
    private const int FIRST_DOOR_SECTION = 51;

    private readonly DiscImage _image;
    private readonly DiscProgram _program;
    private readonly PsxRam _ram = PsxRam.WithoutEmulator;
    private readonly byte[] _screenScripts;
    private readonly GameScript _digimonScript;

    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="InvalidDataException">The file is not an image of the US version of the game. The message tells what it is.</exception>
    public GameDisc(string path)
    {
        Path = path;

        try
        {
            _image = new DiscImage(path);
            CheckVersion();

            _program = new DiscProgram(_image.Read(PROGRAM_FILE));
            Variant = EvolutionData.GetGameVariant(DigimonNames.Read(_program, _ram, EvolutionData.FIRST_CHANGED_DIGIMON), DigimonNames.Read(_program, _ram, EvolutionData.SECOND_CHANGED_DIGIMON));
            _screenScripts = _image.Read(SCREEN_SCRIPTS_FILE);
            _digimonScript = new GameScript(_image.Read(DIGIMON_SCRIPT_FILE));

            Screens = Enumerable.Range(0, byte.MaxValue)
                .Select(id => (byte)id)
                .Where(id => ReadFileName(id) is { Length: > 0 } name && _image.Contains(name + SCREEN_EXTENSION) && _image.Contains(name + PICTURE_EXTENSION))
                .Select(id => new DiscScreen(id, AreaNames.Read(_program, _ram, id), ScreenPlace.Find(ReadFileName(id))))
                .ToList();
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            throw new InvalidDataException(DAMAGED, exception);
        }

        if (Screens.Count == 0)
        {
            throw new InvalidDataException(DAMAGED);
        }
    }

    public string Path { get; }

    /// <summary>The original game or a mod. Null when it is an unknown mod.</summary>
    public GameVariant? Variant { get; }

    public IReadOnlyList<DiscScreen> Screens { get; }

    private void CheckVersion()
    {
        if (!_image.HasFileOf(DIGIMON_SCRIPT_START))
        {
            throw new InvalidDataException("This file is not Digimon World.");
        }

        if (_image.HasFileOf(PAL_PROGRAM))
        {
            throw new InvalidDataException("This is the PAL version.");
        }

        if (_image.HasFileOf(JAPANESE_PROGRAM))
        {
            throw new InvalidDataException("This is the Japanese version.");
        }

        if (!_image.Contains(PROGRAM_FILE) || !_image.Contains(SCREEN_SCRIPTS_FILE) || !_image.Contains(DIGIMON_SCRIPT_FILE))
        {
            throw new InvalidDataException("This is an unknown version of Digimon World.");
        }
    }

    /// <param name="progress">Only tells who is recruited or not available, and which moves the partner knows. Null without a connection.</param>
    /// <exception cref="IOException">The file cannot be read, or is damaged.</exception>
    public ScreenDetails ReadScreen(byte screen, Progress? progress) => ReadSafely(() => CreateDetails(screen, progress));

    /// <returns>Every way between these screens, by a door or by the script.</returns>
    /// <exception cref="IOException">The file cannot be read, or is damaged.</exception>
    public IReadOnlyList<ScreenConnection> ReadConnections(IReadOnlyList<DiscScreen> screens) => ReadSafely(() => FindConnections(screens));

    /// <exception cref="IOException">The file cannot be read, or is damaged.</exception>
    public ScreenPicture ReadPicture(byte screen) => ReadSafely(() => ReadPicture(screen, new ScreenFile(_image.Read(ReadFileName(screen) + SCREEN_EXTENSION))));

    /// <summary>The image can be damaged, or replaced since it was opened. Then the numbers in it lead to places that are not there.</summary>
    private static T ReadSafely<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (IsDamage(exception) || exception is UnauthorizedAccessException)
        {
            throw new IOException(DAMAGED, exception);
        }
    }

    private static bool IsDamage(Exception exception) => exception is ArgumentException or IndexOutOfRangeException or OverflowException or EndOfStreamException;

    private ScreenDetails CreateDetails(byte screen, Progress? progress)
    {
        ScreenFile file = new(_image.Read(ReadFileName(screen) + SCREEN_EXTENSION));
        GameScript script = ReadScript(screen);
        PossibleSpawns digimonSpawns = new(_digimonScript);
        PossibleSpawns itemSpawns = new(script);
        List<DigimonSpawn> spawns = ScreenDigimon.CreateSpawns(_program, _ram, digimonSpawns.GetDigimon(screen)
            .Select(spawn => (spawn.Digimon, spawn.Chances.Index().Where(hour => hour.Item > 0).Select(hour => hour.Index).ToList(), spawn.Chances.Max(), spawn.IsEnemy)));
        List<DigimonPlace> places = file.ReadDigimon();
        List<Recruit> recruits = new RecruitScript(script).GetRecruits()
            .Select(recruit => new Recruit(DigimonNames.Read(_program, _ram, recruit.Digimon), progress?.IsTriggerSet(RecruitScript.GetTrigger(recruit.Digimon)), recruit.Fights))
            .ToList();
        Dictionary<byte, IReadOnlyList<double>>? availablePlaces = progress == null ? null : new PossibleSpawns(_digimonScript, progress.IsTriggerSet).GetPlaces(screen).ToDictionary(placed => placed.Place, placed => placed.Chances);
        List<PlacedDigimon> digimon = digimonSpawns.GetPlaces(screen)
            .Where(placed => placed.Place < places.Count && HasName(places[placed.Place]))
            .Select(placed => (Name: ReadName(places[placed.Place]), Placed: placed))
            .Select(found => new PlacedDigimon(found.Name, places[found.Placed.Place], found.Placed.Chances, GetAvailability(found.Placed.Place, found.Name)))
            .ToList();
        List<(string Name, DigimonPlace Place)> otherRecruits = recruits.Where(recruit => digimon.All(placed => placed.Name != recruit.Name))
            .Select(recruit => (recruit.Name, Place: places.FirstOrDefault(place => HasName(place) && ReadName(place) == recruit.Name)))
            .Where(recruit => recruit.Place != null)
            .Select(recruit => (recruit.Name, recruit.Place!))
            .ToList();

        return new ScreenDetails(
            ReadPicture(screen, file),
            ScreenItems.Read(_program, _ram, itemSpawns.GetItems(), itemSpawns.GetItemChance),
            spawns,
            ScreenDigimon.GetResidents(spawns, screen),
            recruits.Select(recruit => recruit with { IsAvailable = IsAvailable(recruit.Name) }).ToList(),
            EnemyMoves.Read(_program, _ram, places.Select(place => ((int)place.Digimon, place.Moves)), progress?.Partner),
            digimon,
            otherRecruits);

        List<bool> GetAvailability(byte place, string name)
        {
            bool hasJoined = HasJoined(name);

            return Enumerable.Range(0, HOURS_PER_DAY).Select(hour => hasJoined && (availablePlaces == null || availablePlaces.TryGetValue(place, out IReadOnlyList<double>? chances) && chances[hour] > 0)).ToList();
        }

        bool IsAvailable(string name) => progress == null || PossibleSpawns.IsAvailable(_digimonScript, script, screen, progress.IsTriggerSet, id => id < DigimonNames.COUNT && DigimonNames.Read(_program, _ram, id) == name);

        // The script does not check it for a building that the player cannot enter before its owner has joined.
        bool HasJoined(string name) => progress == null || !ScreenDigimon.IsCity(screen) || recruits.Any(recruit => recruit.Name == name)
            || RecruitScript.IsInCity(name, id => DigimonNames.Read(_program, _ram, id), progress.IsTriggerSet);

        static bool HasName(DigimonPlace place) => place.Digimon is >= 0 and < DigimonNames.COUNT;

        string ReadName(DigimonPlace place) => DigimonNames.Read(_program, _ram, place.Digimon);
    }

    private List<ScreenConnection> FindConnections(IReadOnlyList<DiscScreen> screens)
    {
        Dictionary<int, IReadOnlyList<(ScreenDoor Door, PicturePoint? Point)>> doors = screens.ToDictionary(screen => (int)screen.Id, screen => ReadDoors(screen.Id));

        List<ScreenConnection> connections = screens.SelectMany(screen => doors[screen.Id]
                .Where(door => door.Door.Screen != null)
                .Select(door => (door.Point, Screen: door.Door.Screen!.Value, door.Door.Door))
                .Concat(ReadWaysOfScript(screen.Id, doors[screen.Id]))
                .Where(way => way.Screen != screen.Id && doors.ContainsKey(way.Screen))
                .Select(way => new ScreenConnection(screen.Id, (byte)way.Screen, way.Point, way.Door < doors[way.Screen].Count ? doors[way.Screen][way.Door].Point : null)))
            .ToList();
        Dictionary<int, string> places = screens.ToDictionary(screen => (int)screen.Id, screen => screen.Place);
        ILookup<(string From, string To), PicturePoint> entrances = connections.Where(way => way.Entrance != null).ToLookup(way => (places[way.From], places[way.To]), way => way.Entrance!);

        // The number of a section does not always fit the door, but the way back ends at the door where the player left.
        return connections.Select(way => entrances[(places[way.To], places[way.From])].ToList() is { Count: > 0 } exits && (way.Exit == null || !exits.Contains(way.Exit))
                ? way with { Exit = exits[0] }
                : way)
            .ToList();
    }

    /// <returns>With the place on the picture. Null for a door without a place.</returns>
    private IReadOnlyList<(ScreenDoor Door, PicturePoint? Point)> ReadDoors(byte screen)
    {
        ScreenFile file = new(_image.Read(ReadFileName(screen) + SCREEN_EXTENSION));
        ScreenPicture picture = CreatePicture(screen, file, []);

        return file.ReadDoors().Select(door =>
        {
            if (door is { X: 0, Z: 0 } || picture.Width == 0 || picture.Height == 0)
            {
                return (door, (PicturePoint?)null);
            }

            (double x, double y) = picture.GetPosition(door.X, door.Z);

            return (door, new PicturePoint(Math.Clamp(x / picture.Width - 0.5, -0.5, 0.5), Math.Clamp(y / picture.Height - 0.5, -0.5, 0.5)));
        }).ToList();
    }

    private IEnumerable<(PicturePoint? Point, int Screen, int Door)> ReadWaysOfScript(byte screen, IReadOnlyList<(ScreenDoor Door, PicturePoint? Point)> doors)
    {
        GameScript script = ReadScript(screen);

        foreach ((int section, int start) in script.GetSections())
        {
            int door = section - FIRST_DOOR_SECTION;
            PicturePoint? point = door >= 0 && door < doors.Count ? doors[door].Point : null;

            foreach (int command in script.GetReachable(start).Where(command => script.ReadByte(command) == GameScript.GO_TO_SCREEN))
            {
                yield return (point, script.ReadByte(command + 1), script.ReadByte(command + 2));
            }
        }
    }

    private string ReadFileName(byte screen) => AreaNames.ReadFileName(_program, _ram, screen);

    /// <summary>The file has all scripts after each other, and starts with the place of each of them.</summary>
    private GameScript ReadScript(byte screen)
    {
        if (_digimonScript.FindSection(screen) is not { } section || _digimonScript.ReadByte(section) != START_OF_SCREEN)
        {
            return new GameScript([]);
        }

        int entry = _digimonScript.ReadUInt16(section + 2) * 4;
        int start = BitConverter.ToInt32(_screenScripts, entry);
        int end = BitConverter.ToInt32(_screenScripts, entry + 4);

        return new GameScript(_screenScripts[start..(end > start ? end : _screenScripts.Length)]);
    }

    private static ScreenPicture CreatePicture(byte screen, ScreenFile file, int[] pixels) => new(
        screen,
        file.Columns * ScreenMap.PART_LENGTH,
        file.Rows * ScreenMap.PART_LENGTH,
        pixels,
        file.CreateCamera(),
        file.CameraDistance,
        (0, 0),
        []);

    private ScreenPicture ReadPicture(byte screen, ScreenFile file)
    {
        byte[] picture = _image.Read(ReadFileName(screen) + PICTURE_EXTENSION);
        int firstPart = PALETTES_INDEX + BitConverter.ToInt32(picture, PALETTE_COUNT_INDEX) * ScreenMap.PALETTE_SIZE;

        byte[]?[] parts = file.ReadParts().Select(ReadPart).ToArray();

        if (parts.Length == 0)
        {
            return ScreenPicture.Empty;
        }

        return CreatePicture(screen, file, ScreenMap.CreatePixels(parts, picture[PALETTES_INDEX..(PALETTES_INDEX + ScreenMap.PALETTE_SIZE)], file.Columns, file.Rows));

        byte[]? ReadPart(int part)
        {
            int start = firstPart + part * (PART_HEADER_SIZE + ScreenMap.PART_SIZE) + PART_HEADER_SIZE;

            return part >= 0 && start + ScreenMap.PART_SIZE <= picture.Length ? picture[start..(start + ScreenMap.PART_SIZE)] : null;
        }
    }
}