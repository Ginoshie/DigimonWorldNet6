using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Which move the partner can learn from training its brains, and when.
/// </summary>
/// <remarks>
/// The tables are in the part of the program that is only in the memory during a training, so they are stored here. They are the same in Vice.
/// </remarks>
public static class BrainTraining
{
    // The game tries it once when a training takes the brains to one of these or past it. The last one must be reached exactly.
    private static readonly int[] _thresholds = [150, 250, 350, 450, 550, 650, 750, 800, 850, 900, 950, 999];

    // For every specialty, the order in which its moves are learned.
    private static readonly byte[][] _moves =
    [
        [2, 5, 0, 4, 3, 1, 6, 7],
        [43, 44, 42, 46, 45, 41, 40, 47],
        [12, 10, 13, 9, 11, 14, 8, 15],
        [37, 38, 32, 35, 34, 36, 39, 33],
        [23, 19, 20, 21, 18, 16, 17, 22],
        [24, 26, 31, 27, 30, 28, 25, 29],
        [55, 49, 50, 53, 54, 51, 52, 56]
    ];

    // For the first, second and third specialty of the partner, the chance of every place in the list above.
    private static readonly int[][] _chances =
    [
        [0, 25, 22, 20, 18, 15, 12, 10],
        [15, 13, 11, 9, 8, 7, 6, 5],
        [10, 8, 7, 5, 2, 0, 0, 0]
    ];

    /// <returns>Null when there is none left.</returns>
    public static int? FindNextThreshold(int brains) => _thresholds.Where(threshold => threshold > brains).Select(threshold => (int?)threshold).FirstOrDefault();

    /// <returns>The number of the specialty that the move belongs to.</returns>
    public static int GetSpecialty(byte move) => Array.FindIndex(_moves, moves => moves.Contains(move));

    internal static TrainingMove? FindMove(ProcessMemory mem, PsxRam ram, Partner partner)
    {
        // Before the partner is there.
        if (partner.Digimon == 0)
        {
            return null;
        }

        return FindMove(EnemyMoves.ReadSpecialties(mem, ram, partner.Digimon), EnemyMoves.ReadMoves(mem, ram, partner.Digimon), move => partner.Knows(move)) is var (move, chance)
            ? new TrainingMove(EnemyMoves.ReadMoveName(mem, ram, move), chance)
            : null;
    }

    /// <remarks>Every specialty gives the first move that the partner can have but does not know, and the game takes the one with the highest chance.</remarks>
    /// <param name="specialties">255 is none.</param>
    /// <param name="possibleMoves">Everything the partner can have.</param>
    public static (byte Move, int Chance)? FindMove(byte[] specialties, byte[] possibleMoves, Func<byte, bool> isKnown)
    {
        (byte Move, int Chance)? best = null;

        for (int i = 0; i < specialties.Length; i++)
        {
            if (specialties[i] >= _moves.Length)
            {
                continue;
            }

            byte[] moves = _moves[specialties[i]];
            int place = Array.FindIndex(moves, move => !isKnown(move) && possibleMoves.Contains(move));

            if (place >= 0 && (best == null || _chances[i][place] > best.Value.Chance))
            {
                best = (moves[place], _chances[i][place]);
            }
        }

        return best;
    }
}