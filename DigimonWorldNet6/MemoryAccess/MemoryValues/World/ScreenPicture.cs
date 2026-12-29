namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// The picture of a screen, with everyone on it at one moment. It never changes, because the game is read on another thread than the one that shows it.
/// </summary>
public sealed class ScreenPicture(byte? screen, int width, int height, int[] pixels, byte[] camera, int cameraDistance, (int X, int Z) player, IReadOnlyList<MapDigimon> digimon)
{
    // Nine numbers of 2 bytes for the rotation, and from here three of 4 bytes for the position.
    private const int CAMERA_POSITION_INDEX = 20;
    private const double CAMERA_ROTATION_SCALE = 4096;

    public static ScreenPicture Empty { get; } = new(null, 0, 0, [], [], 0, (0, 0), []);

    /// <summary>The screen this is a picture of. While the game loads another one, this stays the previous screen.</summary>
    public byte? Screen { get; } = screen;

    /// <summary>0 while the game loads a screen.</summary>
    public int Width { get; } = width;

    public int Height { get; } = height;

    /// <summary>One number per pixel, as alpha, red, green and blue. Parts without a picture are transparent.</summary>
    public int[] Pixels { get; } = pixels;

    /// <summary>Everyone but the player and the partner, so also the Digimon that do not attack.</summary>
    public IReadOnlyList<MapDigimon> Digimon { get; } = digimon;

    public HashSet<string> NamesOnScreen { get; } = digimon.Select(mapDigimon => mapDigimon.Name).ToHashSet();

    /// <returns>The same screen, with everyone in another place.</returns>
    public ScreenPicture Move((int X, int Z) newPlayer, IReadOnlyList<MapDigimon> newDigimon) => new(Screen, Width, Height, Pixels, camera, cameraDistance, newPlayer, newDigimon);

    /// <returns>The pixel the player stands on.</returns>
    public (double X, double Y) GetPlayerPosition() => GetPosition(player.X, player.Z);

    /// <returns>The pixel a Digimon stands on. It can be outside the picture.</returns>
    public (double X, double Y) GetPosition(MapDigimon mapDigimon) => GetPosition(mapDigimon.X, mapDigimon.Z);

    /// <returns>The pixel in the middle of a tile. It can be just outside the picture.</returns>
    public (double X, double Y) GetTilePosition(short tileX, short tileY) => GetPosition((tileX - 50) * 100 + 50, (50 - tileY) * 100 - 50);

    /// <returns>The pixel of a place in the world of the game. It can be outside the picture.</returns>
    public (double X, double Y) GetPosition(int worldX, int worldZ)
    {
        double depth = Project(2);

        return (Width / 2d + Project(0) * cameraDistance / depth, Height / 2d + Project(1) * cameraDistance / depth);

        double Project(int row) =>
            (BitConverter.ToInt16(camera, row * 6) * worldX + BitConverter.ToInt16(camera, row * 6 + 4) * worldZ) / CAMERA_ROTATION_SCALE
            + BitConverter.ToInt32(camera, CAMERA_POSITION_INDEX + row * 4);
    }
}