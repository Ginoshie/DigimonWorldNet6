using System.Collections.Generic;
using System.Linq;
using MemoryAccess.MemoryValues.World;
using Shared.Enums;

namespace DigimonWorld.Evolution.Calculator.Core.Training;

/// <summary>Which moves a Digimon can learn from training its brains, for when there is no connection. In Vice most Digimon have more moves and other specialties.</summary>
public static class TrainingMoves
{
    private static readonly MoveProfile _noMoves = new([], []);

    // By the number of the move in the game.
    private static readonly string[] _names =
    [
        "Fire Tower", "Prominence Beam", "Spit Fire", "Red Inferno", "Magma Bomb", "Heat Laser", "Infinity Burn", "Meltdown",
        "Thunder Justice", "Spinning Shot", "Electric Cloud", "Megalo Spark", "Static Elect", "Wind Cutter", "Confused Storm", "Hurricane",
        "Giga Freeze", "Ice Statue", "Winter Blast", "Ice Needle", "Water Blit", "Aqua Magic", "Aurora Freeze", "Tear Drop",
        "Power Crane", "All Range Beam", "Metal Sprinter", "Pulse Laser", "Delete Program", "DG Dimension", "Full Potential", "Reverse Program",
        "Poison Powder", "Bug", "Mass Morph", "Insect Plague", "Charm Perfume", "Poison Claw", "Danger Sting", "Green Trap",
        "Tremar", "Muscle Charge", "War Cry", "Sonic Jab", "Dynamite Kick", "Counter", "Megaton Punch", "Buster Dive",
        "Dynamite Kick", "Odor Spray", "Poop Spd Toss", "Big Poop Toss", "Big Rnd Toss", "Poop Rnd Toss", "Rnd Spd Toss", "Horizontal Kick",
        "Ultimate Poop Hell"
    ];

    private static readonly Dictionary<DigimonName, MoveProfile> _original = new()
    {
        [DigimonName.Agumon] = new([0, 255, 1], [2, 5, 0, 4, 3, 43, 41]),
        [DigimonName.Airdramon] = new([2, 0, 255], [12, 10, 13, 9, 11, 14, 15, 2, 5, 1]),
        [DigimonName.Andromon] = new([5, 1, 2], [24, 26, 31, 27, 30, 28, 25, 29, 46, 45, 40, 47, 12, 11]),
        [DigimonName.Angemon] = new([2, 255, 1], [12, 10, 13, 9, 11, 14, 15, 44, 42, 45]),
        [DigimonName.Bakemon] = new([2, 255, 4], [12, 10, 13, 9, 11, 8, 15, 21, 18, 16]),
        [DigimonName.Betamon] = new([4, 255, 2], [19, 20, 21, 18, 16, 12, 10]),
        [DigimonName.Birdramon] = new([0, 2, 255], [2, 5, 0, 4, 3, 1, 7, 13, 9, 15]),
        [DigimonName.Biyomon] = new([2, 255, 0], [10, 13, 9, 14, 15, 2, 5]),
        [DigimonName.Centarumon] = new([0, 1, 255], [2, 5, 0, 4, 3, 1, 7, 45, 41]),
        [DigimonName.Coelamon] = new([4, 255, 3], [23, 19, 20, 21, 18, 16, 17, 37, 38, 35]),
        [DigimonName.Devimon] = new([1, 2, 4], [43, 44, 42, 46, 45, 41, 10, 9, 11, 8, 16, 17]),
        [DigimonName.Digitamamon] = new([0, 2, 4], [2, 5, 0, 4, 3, 1, 6, 7, 9, 11, 14, 8, 15, 23, 21]),
        [DigimonName.Drimogemon] = new([1, 255, 3], [43, 44, 42, 46, 45, 41, 40, 47, 36, 39]),
        [DigimonName.Elecmon] = new([2, 255, 1], [12, 10, 13, 11, 44, 45, 41]),
        [DigimonName.Etemon] = new([1, 2, 6], [43, 44, 42, 46, 45, 41, 40, 47, 9, 11, 8, 55, 56]),
        [DigimonName.Frigimon] = new([4, 255, 1], [23, 19, 20, 21, 18, 16, 17, 22, 43, 41]),
        [DigimonName.Gabumon] = new([1, 255, 0], [43, 44, 42, 46, 40, 5, 0]),
        [DigimonName.Garurumon] = new([4, 0, 1], [19, 21, 18, 16, 17, 2, 0, 4, 42, 46, 47]),
        [DigimonName.Giromon] = new([5, 2, 1], [24, 26, 31, 27, 30, 28, 25, 29, 10, 11, 8, 46, 47]),
        [DigimonName.Greymon] = new([0, 1, 2], [2, 5, 0, 4, 3, 1, 7, 44, 45, 41, 9, 11]),
        [DigimonName.HerculesKabuterimon] = new([3, 1, 0], [37, 38, 32, 35, 34, 36, 39, 33, 46, 45, 41, 47, 3, 1]),
        [DigimonName.Kabuterimon] = new([3, 0, 2], [37, 38, 32, 34, 36, 39, 2, 3, 1, 13, 15]),
        [DigimonName.Kokatorimon] = new([2, 255, 1], [12, 10, 13, 9, 11, 14, 15, 44, 42, 40]),
        [DigimonName.Kunemon] = new([3, 255, 2], [37, 38, 32, 34, 12, 10, 11]),
        [DigimonName.Kuwagamon] = new([3, 1, 2], [37, 38, 32, 34, 36, 39, 43, 41, 13, 9]),
        [DigimonName.Leomon] = new([1, 255, 2], [43, 44, 42, 46, 45, 41, 40, 47, 12, 11]),
        [DigimonName.Mamemon] = new([1, 5, 255], [43, 44, 42, 46, 45, 41, 40, 47, 24, 26, 31, 27, 30]),
        [DigimonName.MegaSeadramon] = new([4, 2, 255], [23, 19, 20, 21, 18, 16, 17, 22, 13, 14, 15]),
        [DigimonName.Megadramon] = new([5, 4, 1], [24, 26, 31, 27, 30, 28, 25, 29, 18, 16, 17, 44, 46]),
        [DigimonName.Meramon] = new([0, 255, 1], [2, 5, 0, 4, 3, 1, 6, 44, 42, 45]),
        [DigimonName.MetalGreymon] = new([5, 0, 1], [24, 26, 31, 27, 30, 28, 25, 29, 5, 6, 7, 46, 40, 47]),
        [DigimonName.MetalMamemon] = new([1, 5, 255], [43, 44, 42, 46, 45, 41, 40, 47, 26, 31, 27, 28, 25]),
        [DigimonName.Mojyamon] = new([4, 1, 3], [19, 20, 21, 18, 16, 22, 44, 46, 34, 39]),
        [DigimonName.Monochromon] = new([0, 1, 3], [2, 5, 3, 1, 7, 46, 45, 40, 35, 34, 39]),
        [DigimonName.Monzaemon] = new([1, 2, 255], [43, 44, 42, 46, 45, 41, 40, 47, 12, 10, 11, 14, 8]),
        [DigimonName.Nanimon] = new([6, 1, 255], [55, 49, 50, 53, 54, 51, 52, 44, 46, 45]),
        [DigimonName.Ninjamon] = new([3, 1, 0], [38, 32, 34, 36, 43, 44, 42, 45, 0, 4]),
        [DigimonName.Numemon] = new([6, 255, 255], [49, 50, 53, 54, 51, 52, 56]),
        [DigimonName.Ogremon] = new([1, 0, 3], [43, 44, 42, 46, 40, 47, 2, 4, 3, 37, 35]),
        [DigimonName.Palmon] = new([3, 255, 4], [37, 32, 34, 36, 23, 20, 21]),
        [DigimonName.Patamon] = new([1, 255, 2], [43, 44, 42, 47, 13, 9, 14]),
        [DigimonName.Penguinmon] = new([4, 255, 3], [19, 20, 21, 18, 16, 37, 36]),
        [DigimonName.Phoenixmon] = new([2, 0, 255], [12, 10, 13, 9, 11, 14, 8, 15, 4, 3, 1, 6, 7]),
        [DigimonName.Piximon] = new([3, 2, 255], [37, 38, 32, 35, 34, 36, 39, 33, 13, 9, 14, 15]),
        [DigimonName.Seadramon] = new([4, 3, 0], [23, 19, 20, 21, 18, 16, 38, 32, 36, 2, 4]),
        [DigimonName.Shellmon] = new([4, 255, 2], [23, 19, 20, 21, 18, 16, 17, 22]),
        [DigimonName.SkullGreymon] = new([1, 4, 5], [43, 42, 46, 45, 41, 40, 47, 18, 16, 17, 27, 25]),
        [DigimonName.Sukamon] = new([6, 255, 255], [55, 49, 50, 53, 54, 51, 52, 56]),
        [DigimonName.Tyrannomon] = new([1, 255, 0], [43, 44, 42, 46, 41, 40, 47, 2, 3, 1]),
        [DigimonName.Unimon] = new([2, 1, 255], [12, 10, 13, 9, 11, 14, 15, 42, 45]),
        [DigimonName.Vademon] = new([5, 255, 3], [24, 26, 31, 27, 30, 28, 25, 29, 36, 39, 33]),
        [DigimonName.Vegiemon] = new([3, 255, 4], [37, 38, 32, 34, 36, 39, 20, 21]),
        [DigimonName.Whamon] = new([4, 255, 3], [23, 19, 20, 21, 18, 16, 17, 22, 32, 36])
    };

    private static readonly Dictionary<DigimonName, MoveProfile> _vice = new()
    {
        [DigimonName.Agumon] = new([0, 1, 255], [2, 5, 0, 4, 3, 43, 41]),
        [DigimonName.Airdramon] = new([2, 0, 255], [12, 10, 13, 9, 11, 14, 8, 15, 2, 5, 0, 1]),
        [DigimonName.Andromon] = new([5, 1, 2], [24, 26, 31, 27, 30, 28, 25, 29, 46, 45, 40, 47, 12, 11, 8]),
        [DigimonName.Angemon] = new([2, 1, 255], [12, 10, 13, 9, 11, 14, 8, 15, 44, 42, 46, 45]),
        [DigimonName.Bakemon] = new([2, 255, 4], [12, 10, 13, 9, 11, 14, 8, 15, 21, 18, 16, 17]),
        [DigimonName.Betamon] = new([4, 2, 255], [19, 20, 21, 18, 16, 12, 10]),
        [DigimonName.Birdramon] = new([0, 2, 255], [2, 5, 0, 4, 3, 1, 7, 13, 9, 11, 8, 15]),
        [DigimonName.Biyomon] = new([2, 0, 255], [10, 13, 9, 14, 15, 2, 5]),
        [DigimonName.Centarumon] = new([0, 1, 2], [2, 5, 0, 4, 3, 1, 7, 45, 41, 8, 15]),
        [DigimonName.Coelamon] = new([4, 3, 255], [23, 19, 20, 21, 18, 16, 17, 37, 38, 35, 34, 36]),
        [DigimonName.Devimon] = new([1, 2, 4], [43, 44, 42, 46, 45, 41, 10, 9, 11, 8, 16, 17]),
        [DigimonName.Digitamamon] = new([0, 2, 4], [2, 5, 0, 4, 3, 1, 6, 7, 9, 11, 14, 8, 15, 23, 21]),
        [DigimonName.Drimogemon] = new([1, 3, 255], [43, 44, 42, 46, 45, 41, 40, 47, 37, 34, 36, 39]),
        [DigimonName.Elecmon] = new([2, 255, 1], [12, 10, 13, 11, 44, 45, 41]),
        [DigimonName.Etemon] = new([1, 2, 6], [43, 44, 42, 46, 45, 41, 40, 47, 9, 11, 14, 8, 55, 49, 56]),
        [DigimonName.Frigimon] = new([4, 255, 1], [23, 19, 20, 21, 18, 16, 17, 22, 43, 45, 41, 40]),
        [DigimonName.Gabumon] = new([1, 255, 0], [43, 44, 42, 46, 40, 5, 0]),
        [DigimonName.Garurumon] = new([4, 0, 1], [19, 21, 18, 16, 17, 2, 0, 4, 3, 42, 46, 47]),
        [DigimonName.Gigadramon] = new([0, 5, 2], [2, 5, 0, 4, 3, 1, 6, 7, 24, 27, 30, 28, 29, 8, 15]),
        [DigimonName.Giromon] = new([5, 2, 1], [24, 26, 31, 27, 30, 28, 25, 29, 10, 9, 11, 8, 46, 45, 47]),
        [DigimonName.Greymon] = new([0, 1, 2], [2, 5, 0, 4, 3, 1, 7, 44, 45, 41, 9, 11]),
        [DigimonName.HerculesKabuterimon] = new([3, 1, 0], [37, 38, 32, 35, 34, 36, 39, 33, 46, 45, 41, 47, 3, 1, 7]),
        [DigimonName.Kabuterimon] = new([3, 0, 2], [37, 38, 32, 34, 36, 39, 2, 3, 1, 13, 8, 15]),
        [DigimonName.Kokatorimon] = new([2, 1, 255], [12, 10, 13, 9, 11, 14, 15, 44, 42, 45, 41, 40]),
        [DigimonName.Kunemon] = new([3, 2, 255], [37, 38, 32, 34, 12, 10, 11]),
        [DigimonName.Kuwagamon] = new([3, 1, 2], [37, 38, 32, 34, 36, 39, 33, 43, 41, 13, 9, 11]),
        [DigimonName.Leomon] = new([1, 2, 255], [43, 44, 42, 46, 45, 41, 40, 47, 12, 13, 9, 11]),
        [DigimonName.Machinedramon] = new([5, 2, 1], [24, 30, 29, 11, 8, 15, 46, 45]),
        [DigimonName.Mamemon] = new([1, 5, 2], [43, 44, 42, 46, 45, 41, 40, 47, 24, 26, 31, 27, 30, 9, 11]),
        [DigimonName.MegaSeadramon] = new([4, 2, 0], [23, 19, 20, 21, 18, 16, 17, 22, 13, 9, 14, 8, 15, 3, 1]),
        [DigimonName.Megadramon] = new([5, 4, 1], [24, 26, 31, 27, 30, 28, 25, 29, 19, 20, 18, 16, 17, 44, 46]),
        [DigimonName.Meramon] = new([0, 1, 255], [2, 5, 0, 4, 3, 1, 6, 7, 44, 42, 45, 41]),
        [DigimonName.MetalEtemon] = new([1, 2, 5], [43, 44, 46, 45, 40, 47, 12, 9, 11, 14, 8, 27, 30, 28, 29]),
        [DigimonName.MetalGreymon] = new([5, 0, 1], [24, 26, 31, 27, 30, 28, 25, 29, 5, 6, 7, 46, 40, 47]),
        [DigimonName.MetalMamemon] = new([1, 5, 255], [43, 44, 42, 46, 45, 41, 40, 47, 24, 26, 31, 27, 30, 28, 25]),
        [DigimonName.Mojyamon] = new([4, 1, 3], [19, 20, 21, 18, 16, 17, 22, 44, 46, 45, 34, 39]),
        [DigimonName.Monochromon] = new([0, 1, 3], [2, 5, 3, 1, 7, 46, 45, 41, 40, 35, 34, 39]),
        [DigimonName.Monzaemon] = new([1, 2, 255], [43, 44, 42, 46, 45, 41, 40, 47, 12, 10, 9, 11, 14, 8]),
        [DigimonName.Myotismon] = new([2, 4, 1], [9, 11, 14, 8, 15, 19, 20, 18, 16, 17, 22, 42, 46, 45, 41]),
        [DigimonName.Nanimon] = new([6, 1, 255], [55, 49, 50, 53, 54, 51, 52, 44, 42, 46, 45, 41]),
        [DigimonName.Ninjamon] = new([3, 1, 0], [38, 32, 34, 36, 43, 44, 42, 47, 2, 5, 0, 4]),
        [DigimonName.Numemon] = new([6, 255, 255], [55, 49, 50, 53, 54, 51, 52, 56]),
        [DigimonName.Ogremon] = new([1, 0, 3], [43, 44, 42, 46, 45, 40, 47, 2, 4, 3, 37, 35]),
        [DigimonName.Palmon] = new([3, 4, 255], [37, 32, 34, 36, 23, 20, 21]),
        [DigimonName.Panjyamon] = new([1, 4, 2], [43, 44, 46, 45, 41, 40, 47, 19, 21, 16, 17, 22, 12, 11, 8]),
        [DigimonName.Patamon] = new([1, 2, 255], [43, 44, 42, 47, 13, 9, 14]),
        [DigimonName.Penguinmon] = new([4, 3, 255], [19, 20, 21, 18, 16, 37, 36]),
        [DigimonName.Phoenixmon] = new([2, 0, 255], [12, 10, 13, 9, 11, 14, 8, 15, 5, 0, 4, 3, 1, 6, 7]),
        [DigimonName.Piximon] = new([3, 2, 4], [37, 38, 32, 35, 34, 36, 39, 33, 13, 9, 11, 14, 15, 20, 21]),
        [DigimonName.Seadramon] = new([4, 3, 0], [23, 19, 20, 21, 18, 16, 38, 32, 36, 2, 4, 3]),
        [DigimonName.Shellmon] = new([4, 3, 255], [23, 19, 20, 21, 18, 16, 17, 22, 32, 35, 34, 36]),
        [DigimonName.SkullGreymon] = new([1, 4, 5], [43, 42, 46, 45, 41, 40, 47, 18, 16, 17, 27, 25]),
        [DigimonName.Sukamon] = new([6, 255, 255], [55, 49, 50, 53, 54, 51, 52, 56]),
        [DigimonName.Tyrannomon] = new([1, 0, 255], [43, 44, 42, 46, 45, 41, 40, 47, 2, 3, 1, 7]),
        [DigimonName.Unimon] = new([2, 1, 255], [12, 10, 13, 9, 11, 14, 15, 42, 46, 45, 41]),
        [DigimonName.Vademon] = new([5, 3, 2], [24, 26, 31, 27, 30, 28, 25, 29, 35, 36, 39, 33, 9, 11, 15]),
        [DigimonName.Vegiemon] = new([3, 4, 6], [37, 38, 32, 35, 34, 36, 39, 33, 20, 21, 50, 56]),
        [DigimonName.Weregarurumon] = new([1, 4, 2], [43, 44, 42, 46, 45, 41, 47, 19, 18, 16, 17, 22, 13, 11, 8]),
        [DigimonName.Whamon] = new([4, 3, 255], [23, 19, 20, 21, 18, 16, 17, 22, 32, 34, 36, 39])
    };

    /// <summary>The numbers of all moves in the game that are not finishers.</summary>
    public static IEnumerable<byte> All => Enumerable.Range(0, _names.Length).Select(move => (byte)move);

    public static string GetName(byte move) => _names[move];

    /// <returns>For every specialty the moves in the order in which the Digimon learns them. Empty for a Fresh or In-Training.</returns>
    public static IReadOnlyList<byte> Get(DigimonName digimon, bool isVice) => GetProfile(digimon, isVice).Moves;

    /// <returns>Null when there is nothing left to learn.</returns>
    public static TrainingMove? FindNext(DigimonName digimon, bool isVice, IReadOnlySet<byte> knownMoves)
    {
        MoveProfile profile = GetProfile(digimon, isVice);

        return BrainTraining.FindMove(profile.Specialties, profile.Moves, knownMoves.Contains) is var (move, chance) ? new TrainingMove(GetName(move), chance) : null;
    }

    private static MoveProfile GetProfile(DigimonName digimon, bool isVice) => (isVice ? _vice : _original).GetValueOrDefault(digimon, _noMoves);

    /// <param name="Specialties">The place decides the chance. 255 is none.</param>
    private sealed record MoveProfile(byte[] Specialties, byte[] Moves);
}