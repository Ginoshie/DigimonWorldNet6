using System.Text;
using MemoryAccess.Core;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// Reads the moves of the Digimon on a screen, and which ones the partner can learn from them.
/// </summary>
/// <remarks>
/// After a battle the game goes through the moves that were used. The partner can learn the ones that are in its own list and fit one of its specialties.
/// </remarks>
public static class EnemyMoves
{
    private const int POINTER_MASK = 0x001FFFFF;

    // Every Digimon that the map has, also the ones that are only there at another time. The ID is -1 for an empty place.
    private const int MAP_DIGIMON_OFFSET = 0x0013CB50;
    private const int MAP_DIGIMON_ENTRY_SIZE = 196;
    private const int MAP_DIGIMON_COUNT = 8;

    // The stats of the same Digimon, in the same order.
    private const int USED_MOVES_OFFSET = 0x00155828 + 0x44;
    private const int USED_MOVES_ENTRY_SIZE = 104;
    private const int USED_MOVES_COUNT = 4;
    // The game stores the number of the animation. The first one belongs to the first move in the list of the Digimon.
    private const int FIRST_MOVE_ANIMATION = 46;

    private const int PARTNER_OFFSET = 0x001557A8;
    private const int LEARNED_OFFSET = 0x00155800;
    private const int LEARNED_SIZE = 8;

    private const int DIGIMON_OFFSET = 0x0012CEB4;
    private const int DIGIMON_ENTRY_SIZE = 52;
    private const int DIGIMON_SPECIALTIES_INDEX = 30;
    private const int SPECIALTY_COUNT = 3;
    private const int DIGIMON_MOVES_INDEX = 35;
    private const int DIGIMON_MOVE_COUNT = 16;

    // The moves after these are finishers, which cannot be learned.
    private const int MOVE_COUNT = 58;
    private const int MOVE_NAME_POINTERS_OFFSET = 0x00126054;
    private const int MOVE_NAME_LENGTH = 24;
    private const int MOVE_SPECIALTIES_OFFSET = 0x0012623C + 9;
    private const int MOVE_ENTRY_SIZE = 16;
    // One chance for every place that the specialty can have in the list of the partner.
    private const int CHANCES_OFFSET = 0x00125FA4;

    public static Partner ReadPartner(ProcessMemory mem, PsxRam ram) => new(mem.ReadByte(ram.A(PARTNER_OFFSET)), mem.ReadBytes(ram.A(LEARNED_OFFSET), LEARNED_SIZE));

    public static List<EnemyMove> Read(ProcessMemory mem, PsxRam ram)
    {
        List<(int Digimon, IReadOnlyList<byte> Animations)> digimonOnScreen = [];

        for (int index = 0; index < MAP_DIGIMON_COUNT; index++)
        {
            digimonOnScreen.Add((
                mem.ReadInt16(ram.A(MAP_DIGIMON_OFFSET + index * MAP_DIGIMON_ENTRY_SIZE)),
                mem.ReadBytes(ram.A(USED_MOVES_OFFSET + index * USED_MOVES_ENTRY_SIZE), USED_MOVES_COUNT)));
        }

        return Read(mem, ram, digimonOnScreen, ReadPartner(mem, ram));
    }

    /// <param name="mem">Where the tables of the game are.</param>
    /// <param name="digimonOnScreen">The IDs with the animations of the moves they use.</param>
    /// <param name="partner">Null when it is not known.</param>
    public static List<EnemyMove> Read(ProcessMemory mem, PsxRam ram, IEnumerable<(int Digimon, IReadOnlyList<byte> Animations)> digimonOnScreen, Partner? partner)
    {
        byte[] partnerMoves = partner == null ? [] : ReadMoves(partner.Digimon);
        byte[] partnerSpecialties = partner == null ? [] : mem.ReadBytes(ram.A(DIGIMON_OFFSET + partner.Digimon * DIGIMON_ENTRY_SIZE + DIGIMON_SPECIALTIES_INDEX), SPECIALTY_COUNT);
        List<EnemyMove> moves = [];

        foreach ((int digimon, IReadOnlyList<byte> animations) in digimonOnScreen)
        {
            if (digimon is < 0 or >= DigimonNames.COUNT)
            {
                continue;
            }

            string name = DigimonNames.Read(mem, ram, digimon);
            byte[] ownMoves = ReadMoves(digimon);

            moves.AddRange(animations
                .Select(animation => animation - FIRST_MOVE_ANIMATION)
                .Where(place => place is >= 0 and < DIGIMON_MOVE_COUNT)
                .Select(place => ownMoves[place])
                .Where(move => move < MOVE_COUNT)
                .Select(move => CreateMove(name, move)));
        }

        return moves.Distinct().OrderBy(move => move.Status).ToList();

        byte[] ReadMoves(int digimon) => mem.ReadBytes(ram.A(DIGIMON_OFFSET + digimon * DIGIMON_ENTRY_SIZE + DIGIMON_MOVES_INDEX), DIGIMON_MOVE_COUNT);

        EnemyMove CreateMove(string digimon, byte move)
        {
            string name = Encoding.ASCII.GetString(mem.ReadBytes(ram.A(mem.ReadInt32(ram.A(MOVE_NAME_POINTERS_OFFSET + move * 4)) & POINTER_MASK), MOVE_NAME_LENGTH)).Split('\0')[0];

            if (partner == null)
            {
                return new EnemyMove(digimon, name, MoveStatus.Unknown, 0);
            }

            if ((partner.LearnedMoves[move / 8] & 1 << move % 8) != 0)
            {
                return new EnemyMove(digimon, name, MoveStatus.Learned, 0);
            }

            int specialty = Array.IndexOf(partnerSpecialties, mem.ReadByte(ram.A(MOVE_SPECIALTIES_OFFSET + move * MOVE_ENTRY_SIZE)));
            int chance = specialty >= 0 && partnerMoves.Contains(move) ? mem.ReadByte(ram.A(CHANCES_OFFSET + move * SPECIALTY_COUNT + specialty)) : 0;

            return new EnemyMove(digimon, name, chance > 0 ? MoveStatus.CanLearn : MoveStatus.CannotLearn, chance);
        }
    }
}