using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The picture of the screen the player is on, and where the tiles, the player and the other Digimon are on it.
/// </summary>
/// <remarks>The game keeps the whole picture in memory as parts of 128 by 128 pixels, and shows the piece around the player. During a battle everything stays as it was.</remarks>
public sealed class ScreenMap(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    // The game moves everyone 20 times per second. Reading more often than that finds every step soon after it happens.
    // The picture is large and hardly ever changes, so that is only read once per second.
    private const int POSITION_UPDATES_PER_SECOND = 60;

    // Higher than 0 from the moment the screen starts to turn black. The game then moves everyone to their places on the next screen, before the number of the screen changes.
    private const int BLACK_SCREEN_OFFSET = 0x00134CB0;
    // 0.75 seconds, because what comes from RetroArch can be almost that old.
    private const int UPDATES_AFTER_BLACK_SCREEN = POSITION_UPDATES_PER_SECOND * 3 / 4;

    private const int POINTER_MASK = 0x001FFFFF;
    private const int CURRENT_SCREEN_OFFSET = 0x00134DA8;

    // The first three palettes are for day, evening and night. The first one is the easiest to see.
    private const int PALETTE_POINTER_OFFSET = 0x00150C70;
    internal const int PALETTE_SIZE = 512;
    // Right before the palettes. While the game loads a screen, another file is in this place, which has a much higher number here. The size before it is wrong for some screens.
    private const int PALETTE_COUNT_INDEX = -4;
    private const int MAXIMUM_PALETTES = 5;

    private const int PARTS_OFFSET = 0x0014F084;
    private const int PARTS_ENTRY_SIZE = 20;
    private const int PARTS_ID_INDEX = 4;
    private const int MAXIMUM_PARTS = 35;
    private const short NO_PART = -1;
    private const int COLUMNS_OFFSET = 0x00150C3C;
    private const int ROWS_OFFSET = 0x00150C3D;
    internal const int PART_LENGTH = 128;
    internal const int PART_SIZE = PART_LENGTH * PART_LENGTH;

    // The rotation (9 times 2 bytes, then 2 empty bytes) and the position (3 times 4 bytes) of the camera.
    private const int CAMERA_OFFSET = 0x00136F84;
    private const int CAMERA_SIZE = 32;
    private const int CAMERA_DISTANCE_OFFSET = 0x00134ED4;

    // Pointers to the player, the partner and up to 8 other Digimon. 0 is empty.
    private const int CHARACTERS_OFFSET = 0x0012F344;
    private const int FIRST_DIGIMON_INDEX = 2;
    private const int CHARACTER_COUNT = 10;
    private const int CHARACTER_MODEL_INDEX = 0x04;
    // Off for a defeated Digimon, which keeps its place in the list.
    private const int CHARACTER_IS_VISIBLE_INDEX = 0x34;
    // The height is between the two, and is always 0 on the ground.
    private const int MODEL_X_INDEX = 0x78;
    private const int MODEL_Z_INDEX = 0x80;

    // What the game knows about each of the other Digimon, in the same order as the pointers.
    private const int PLACES_OFFSET = 0x0013CB50;
    private const int PLACES_ENTRY_SIZE = 196;
    private const int PLACE_X_INDEX = 0xA8;
    private const int PLACE_Z_INDEX = 0xAC;
    private const int PLACE_RANGE_INDEX = 0xB4;
    private const int PLACE_BEHAVIOR_INDEX = 0xBC;

    private byte? _screen;
    private byte[] _data = [];
    private (int X, int Z) _player;
    private int _updatesToWait;

    private ScreenMap() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static ScreenMap Empty { get; } = new();

    /// <summary>False until the player starts a new game or loads a save.</summary>
    internal bool PlayerIsThere => ReadCharacter(0) != 0;

    public ScreenPicture Picture { get; private set; } = ScreenPicture.Empty;

    protected override TimeSpan UpdateInterval => TimeSpan.FromSeconds(1d / POSITION_UPDATES_PER_SECOND);

    protected override void OnInterval(long count)
    {
        bool isVisibleAgain = _updatesToWait == 1;

        if (_updatesToWait > 0)
        {
            _updatesToWait--;
        }

        if (isVisibleAgain || count % POSITION_UPDATES_PER_SECOND == 0)
        {
            OnUpdateData();
        } else
        {
            UpdatePositions();
        }
    }

    /// <summary>Only reads where everyone is, and leaves the picture as it is.</summary>
    public void UpdatePositions()
    {
        if (ChangesScreen() || Picture.Width == 0 || GameState.IsInBattle(mem, ram) || mem.ReadByte(ram.A(CURRENT_SCREEN_OFFSET)) != _screen)
        {
            return;
        }

        // After a battle the game loads the same screen again.
        int columns = mem.ReadByte(ram.A(COLUMNS_OFFSET));
        int rows = mem.ReadByte(ram.A(ROWS_OFFSET));

        if (columns * PART_LENGTH != Picture.Width || rows * PART_LENGTH != Picture.Height || !IsPaletteLoaded(ReadPalettePointer()) || Enumerable.Range(0, columns * rows).Any(IsPartLoading))
        {
            return;
        }

        (int X, int Z) player = ReadPosition(ReadCharacter(0));
        List<MapDigimon> digimon = ReadDigimon();

        if (GameState.IsInBattle(mem, ram) || player == _player && digimon.SequenceEqual(Picture.Digimon))
        {
            return;
        }

        _player = player;
        Picture = Picture.Move(player, digimon);

        EmulatorLinkEventHub.SignalScreenMapSynchronized();
    }

    protected override void OnUpdateData()
    {
        if (ChangesScreen() || GameState.IsInBattle(mem, ram))
        {
            return;
        }

        byte screen = mem.ReadByte(ram.A(CURRENT_SCREEN_OFFSET));
        int columns = mem.ReadByte(ram.A(COLUMNS_OFFSET));
        int rows = mem.ReadByte(ram.A(ROWS_OFFSET));
        int palette = ReadPalettePointer();

        if (columns * rows is 0 or > MAXIMUM_PARTS || !IsPaletteLoaded(palette))
        {
            // After a battle the game loads the same screen again.
            if (screen == _screen)
            {
                return;
            }

            columns = 0;
            rows = 0;
        }

        // On a new screen the parts have no place yet until all of them are loaded. Until then the previous picture stays.
        if (Enumerable.Range(0, columns * rows).Any(IsPartLoading))
        {
            return;
        }

        // The game can still be loading the picture, so read all of it every time and only go on when something changed.
        byte[] camera = mem.ReadBytes(ram.A(CAMERA_OFFSET), CAMERA_SIZE);
        int cameraDistance = mem.ReadInt32(ram.A(CAMERA_DISTANCE_OFFSET));
        byte[]?[] parts = Enumerable.Range(0, columns * rows).Select(ReadPart).ToArray();
        byte[] colors = mem.ReadBytes(ram.A(palette), PALETTE_SIZE);
        byte[] data = [.. camera, .. BitConverter.GetBytes(cameraDistance), .. colors, .. parts.SelectMany(part => part ?? [])];

        (int X, int Z) player = ReadPosition(ReadCharacter(0));
        List<MapDigimon> digimon = ReadDigimon();

        // A battle that started while reading has already replaced a part of it.
        if (GameState.IsInBattle(mem, ram))
        {
            return;
        }

        _screen = screen;
        bool isSamePicture = columns * PART_LENGTH == Picture.Width && rows * PART_LENGTH == Picture.Height && (Picture.Width == 0 || data.AsSpan().SequenceEqual(_data));

        if (isSamePicture && screen == Picture.Screen && (Picture.Width == 0 || player == _player && digimon.SequenceEqual(Picture.Digimon)))
        {
            return;
        }

        _player = player;
        _data = data;
        Picture = new ScreenPicture(
            screen,
            columns * PART_LENGTH,
            rows * PART_LENGTH,
            isSamePicture ? Picture.Pixels : CreatePixels(parts, colors, columns, rows),
            camera,
            cameraDistance,
            player,
            digimon);

        EmulatorLinkEventHub.SignalScreenMapSynchronized();
    }

    private bool ChangesScreen()
    {
        if (mem.ReadInt16(ram.A(BLACK_SCREEN_OFFSET)) != 0)
        {
            _updatesToWait = UPDATES_AFTER_BLACK_SCREEN;
        }

        return _updatesToWait > 0;
    }

    private List<MapDigimon> ReadDigimon()
    {
        List<MapDigimon> digimon = [];

        for (int index = FIRST_DIGIMON_INDEX; index < CHARACTER_COUNT; index++)
        {
            int character = ReadCharacter(index);

            if (character == 0 || mem.ReadByte(ram.A(character + CHARACTER_IS_VISIBLE_INDEX)) == 0 || mem.ReadInt32(ram.A(character)) is not (>= 0 and < DigimonNames.COUNT and int id))
            {
                continue;
            }

            (int x, int z) = ReadPosition(character);
            digimon.Add(new MapDigimon(DigimonNames.Read(mem, ram, id), x, z, ReadChargeArea(index - FIRST_DIGIMON_INDEX)));
        }

        return digimon;
    }

    private ChargeArea ReadChargeArea(int index)
    {
        byte[] place = mem.ReadBytes(ram.A(PLACES_OFFSET + index * PLACES_ENTRY_SIZE), PLACES_ENTRY_SIZE);

        return ChargeArea.Create(place[PLACE_BEHAVIOR_INDEX], ReadInt16(PLACE_X_INDEX), ReadInt16(PLACE_Z_INDEX), ReadInt16(PLACE_RANGE_INDEX));

        short ReadInt16(int position) => BitConverter.ToInt16(place, position);
    }

    private int ReadCharacter(int index) => mem.ReadInt32(ram.A(CHARACTERS_OFFSET + index * 4)) & POINTER_MASK;

    private (int X, int Z) ReadPosition(int character)
    {
        int model = mem.ReadInt32(ram.A(character + CHARACTER_MODEL_INDEX)) & POINTER_MASK;

        return (mem.ReadInt32(ram.A(model + MODEL_X_INDEX)), mem.ReadInt32(ram.A(model + MODEL_Z_INDEX)));
    }

    private int ReadPalettePointer() => mem.ReadInt32(ram.A(PALETTE_POINTER_OFFSET)) & POINTER_MASK;

    private bool IsPaletteLoaded(int palette) => mem.ReadInt32(ram.A(palette + PALETTE_COUNT_INDEX)) is >= 1 and <= MAXIMUM_PALETTES;

    private bool IsPartLoading(int index)
    {
        int offset = PARTS_OFFSET + index * PARTS_ENTRY_SIZE;

        return mem.ReadInt16(ram.A(offset + PARTS_ID_INDEX)) != NO_PART && (mem.ReadInt32(ram.A(offset)) & POINTER_MASK) == 0;
    }

    private byte[]? ReadPart(int index)
    {
        int offset = PARTS_OFFSET + index * PARTS_ENTRY_SIZE;

        return mem.ReadInt16(ram.A(offset + PARTS_ID_INDEX)) == NO_PART
            ? null
            : mem.ReadBytes(ram.A(mem.ReadInt32(ram.A(offset)) & POINTER_MASK), PART_SIZE);
    }

    internal static int[] CreatePixels(byte[]?[] parts, byte[] colors, int columns, int rows)
    {
        int[] palette = Enumerable.Range(0, PALETTE_SIZE / 2).Select(index => ToArgb(BitConverter.ToUInt16(colors, index * 2))).ToArray();
        int width = columns * PART_LENGTH;
        int[] pixels = new int[width * rows * PART_LENGTH];

        for (int index = 0; index < parts.Length; index++)
        {
            if (parts[index] is not { } part)
            {
                continue;
            }

            int start = index / columns * PART_LENGTH * width + index % columns * PART_LENGTH;

            for (int pixel = 0; pixel < PART_SIZE; pixel++)
            {
                pixels[start + pixel / PART_LENGTH * width + pixel % PART_LENGTH] = palette[part[pixel]];
            }
        }

        return pixels;
    }

    // The PlayStation has 5 bits per color, with red in the lowest bits.
    private static int ToArgb(ushort color) => 0xFF << 24 | Expand(color) << 16 | Expand(color >> 5) << 8 | Expand(color >> 10);

    private static int Expand(int color) => (color & 31) * 255 / 31;
}