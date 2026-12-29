namespace MemoryAccess.MemoryValues.World;

/// <summary>How a Digimon goes to the player: when they enter a square around its own place, which stays there while the Digimon walks. Only a command for scenes can move it.</summary>
/// <param name="X">The place of the Digimon, also when it never goes to the player.</param>
/// <param name="Range">From the middle to each side. 0 when it does not run to the player who comes close.</param>
/// <param name="FollowsPlayer">Whether it goes to the player from anywhere on the screen. Only Agumon in the Native Forest does.</param>
public sealed record ChargeArea(int X, int Z, int Range, bool FollowsPlayer = false)
{
    public static ChargeArea None { get; } = new(0, 0, 0);

    /// <summary>Empty when it never runs to the player who comes close.</summary>
    public IReadOnlyList<(int X, int Z)> Corners => Range == 0
        ? []
        : [(X - Range, Z - Range), (X + Range, Z - Range), (X + Range, Z + Range), (X - Range, Z + Range)];

    /// <param name="behavior">With other behaviors than these it only looks at the player, or does nothing. The ones that follow also have a range, but by a mistake in the game it is always large enough.</param>
    public static ChargeArea Create(int behavior, int x, int z, int range) => behavior switch
    {
        3 or 4 or 5 or 12 or 13 or 14 when range > 0 => new ChargeArea(x, z, range),
        6 or 7 or 15 or 16 when range > 0 => new ChargeArea(x, z, 0, true),
        _ => new ChargeArea(x, z, 0)
    };
}