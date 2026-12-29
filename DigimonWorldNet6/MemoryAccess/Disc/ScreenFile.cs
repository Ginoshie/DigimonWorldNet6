using MemoryAccess.MemoryValues.World;

namespace MemoryAccess.Disc;

/// <summary>
/// Reads what the disc has about one screen: the camera, the parts of the picture, and the places of the Digimon.
/// </summary>
/// <remarks>
/// The file starts with the places of its sections. The first section has the camera and the picture.
/// The last one has the tiles, and the one before it the doors and the Digimon.
/// </remarks>
public sealed class ScreenFile(byte[] file)
{
    private const int CAMERA_DISTANCE_INDEX = 27 * 4;
    private const int COLUMNS_INDEX = 36 * 4;
    private const int ROWS_INDEX = 37 * 4;
    private const int PARTS_INDEX = 38 * 4;
    private const int MAXIMUM_PARTS = 35;

    private const double CAMERA_ROTATION_SCALE = 4096;
    // The game puts the camera twice as far away as the file says.
    private const int CAMERA_POSITION_SCALE = 2;

    // The doors are stored per number: first the X of all doors, then the height, the Z, the direction, the screen and the door behind them.
    private const int DOOR_COUNT = 10;
    private const int DOOR_Z_INDEX = 2 * DOOR_COUNT * 2;
    private const int DOOR_SCREEN_INDEX = 4 * DOOR_COUNT * 2;
    private const int DOOR_TARGET_INDEX = 5 * DOOR_COUNT * 2;

    private const int DIGIMON_COUNT_INDEX = 120;
    // An entry of a Digimon. After it come as many points as it has steps, of three numbers each.
    private const int ENTRY_SIZE = 84;
    private const int POINT_SIZE = 6;
    private const int X_INDEX = 4;
    private const int Z_INDEX = 8;
    private const int BEHAVIOR_INDEX = 2;
    private const int RANGE_INDEX = 16;
    private const int MOVES_INDEX = 44;
    private const int MOVE_COUNT = 4;
    private const int STEP_COUNT_INDEX = 66;
    private const int STEPS_INDEX = 68;
    private const int MAXIMUM_STEPS = 8;
    private const int WAIT = 0;
    private const int WALK = 1;
    private const int RUN = 2;
    // One tile. Some Digimon have two points next to each other. With a wait in between they only look in another direction.
    // Without one they never stop walking, so they go around in circles. How large those are is measured in the game.
    private const int SMALLEST_ROUTE = 100;
    private const int WALK_CIRCLE_RANGE = 150;
    private const int RUN_CIRCLE_RANGE = 300;

    private readonly int _setup = BitConverter.ToInt32(file, 0);

    public int CameraDistance => ReadInt32(_setup + CAMERA_DISTANCE_INDEX);

    public int Columns => ReadInt32(_setup + COLUMNS_INDEX);

    public int Rows => ReadInt32(_setup + ROWS_INDEX);

    /// <returns>The number of every part in the file with the picture, from left to right and top to bottom. -1 when the part has no picture.</returns>
    public IReadOnlyList<int> ReadParts() => Columns * Rows is > 0 and <= MAXIMUM_PARTS
        ? Enumerable.Range(0, Columns * Rows).Select(index => ReadInt32(_setup + PARTS_INDEX + index * 4)).ToList()
        : [];

    /// <returns>The rotation and the position of the camera, in the same form as the game has them in memory.</returns>
    public byte[] CreateCamera()
    {
        double[] eye = ReadVector(0);
        double[] target = ReadVector(12);
        double[] forward = Normalize([target[0] - eye[0], target[1] - eye[1], target[2] - eye[2]]);
        // The camera is never tilted, so its right side is level.
        double[] right = Normalize([forward[2], 0, -forward[0]]);
        double[] down =
        [
            forward[1] * right[2] - forward[2] * right[1],
            forward[2] * right[0] - forward[0] * right[2],
            forward[0] * right[1] - forward[1] * right[0]
        ];
        double[][] rotation = [right, down, forward];

        return
        [
            .. rotation.SelectMany(row => row).SelectMany(value => BitConverter.GetBytes((short)Math.Round(value * CAMERA_ROTATION_SCALE))),
            0, 0,
            .. rotation.SelectMany(row => BitConverter.GetBytes((int)Math.Round(-CAMERA_POSITION_SCALE * (row[0] * eye[0] + row[1] * eye[1] + row[2] * eye[2]))))
        ];

        double[] ReadVector(int index) => [ReadInt32(_setup + index), ReadInt32(_setup + index + 4), ReadInt32(_setup + index + 8)];
    }

    /// <returns>In the order of the file, because other screens and the script use their number.</returns>
    public IReadOnlyList<ScreenDoor> ReadDoors()
    {
        int doors = ReadInt32((_setup / 4 - 2) * 4);

        return Enumerable.Range(0, DOOR_COUNT).Select(door => doors + door * 2).Select(door =>
        {
            int screen = ReadInt16(door + DOOR_SCREEN_INDEX);
            int target = ReadInt16(door + DOOR_TARGET_INDEX);

            return new ScreenDoor(ReadInt16(door), ReadInt16(door + DOOR_Z_INDEX), screen >= 0 && target is >= 0 and < DOOR_COUNT ? screen : null, target);
        }).ToList();
    }

    /// <returns>In the order of the file, because the script uses their number.</returns>
    public List<DigimonPlace> ReadDigimon()
    {
        List<DigimonPlace> places = [];
        int sections = _setup / 4;
        int doors = ReadInt32((sections - 2) * 4);
        int end = ReadInt32((sections - 1) * 4);
        int count = ReadInt16(doors + DIGIMON_COUNT_INDEX);
        int entry = doors + DIGIMON_COUNT_INDEX + 2;

        // One screen has more doors than fit, so its number of Digimon is wrong.
        for (int index = 0; index < count && entry + ENTRY_SIZE <= end; index++)
        {
            places.Add(ReadDigimon(entry));
            entry += ENTRY_SIZE + ReadInt16(entry + STEP_COUNT_INDEX) * POINT_SIZE;
        }

        return places;
    }

    private DigimonPlace ReadDigimon(int entry)
    {
        int steps = Math.Clamp((int)ReadInt16(entry + STEP_COUNT_INDEX), 0, MAXIMUM_STEPS);
        List<(int X, int Z)> points = Enumerable.Range(0, steps)
            .Where(step => ReadInt16(entry + STEPS_INDEX + step * 2) is WALK or RUN)
            .Select(step => entry + ENTRY_SIZE + step * POINT_SIZE)
            .Select(point => ((int)ReadInt16(point), (int)ReadInt16(point + 4)))
            .ToList();
        ChargeArea chargeArea = ChargeArea.Create(ReadInt16(entry + BEHAVIOR_INDEX), ReadInt16(entry + X_INDEX), ReadInt16(entry + Z_INDEX), ReadInt16(entry + RANGE_INDEX));
        List<short> kinds = Enumerable.Range(0, steps).Select(step => ReadInt16(entry + STEPS_INDEX + step * 2)).ToList();
        bool isRoute = points.Count > 0 && Math.Max(points.Max(point => point.X) - points.Min(point => point.X), points.Max(point => point.Z) - points.Min(point => point.Z)) >= SMALLEST_ROUTE;

        return new DigimonPlace(
            ReadInt16(entry),
            ReadInt16(entry + X_INDEX),
            ReadInt16(entry + Z_INDEX),
            // It leaves its route right away to go to the player.
            isRoute && !chargeArea.FollowsPlayer ? points : [],
            points.Count == 0 || isRoute || chargeArea.FollowsPlayer || kinds.Contains(WAIT) ? 0 : kinds.Contains(RUN) ? RUN_CIRCLE_RANGE : WALK_CIRCLE_RANGE,
            chargeArea,
            Enumerable.Range(0, MOVE_COUNT).Select(move => (byte)ReadInt16(entry + MOVES_INDEX + move * 2)).ToList());
    }

    private static double[] Normalize(double[] vector)
    {
        double length = Math.Sqrt(vector.Sum(value => value * value));

        return vector.Select(value => value / length).ToArray();
    }

    private short ReadInt16(int position) => BitConverter.ToInt16(file, position);

    private int ReadInt32(int position) => BitConverter.ToInt32(file, position);
}