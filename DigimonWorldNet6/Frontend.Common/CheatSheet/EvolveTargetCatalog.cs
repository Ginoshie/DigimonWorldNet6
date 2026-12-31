using System;
using System.Collections.Generic;
using System.Linq;

namespace DigimonWorld.Frontend.Common.CheatSheet;

/// <summary>
/// The values the game accepts to force an evolution, "No Evolution" first and the rest by name.
/// </summary>
public static class EvolveTargetCatalog
{
    private const int NO_EVOLUTION_VALUE = 65535;

    public static IReadOnlyList<EvolveTargetOption> Targets { get; } =
    [
        .. new EvolveTargetOption[]
        {
            new(NO_EVOLUTION_VALUE, "No Evolution"),
            new(0, "Tamer"),
            new(1, "Botamon"),
            new(2, "Koromon"),
            new(3, "Agumon"),
            new(4, "Betamon"),
            new(5, "Greymon"),
            new(6, "Devimon"),
            new(7, "Airdramon"),
            new(8, "Tyrannomon"),
            new(9, "Meramon"),
            new(10, "Seadramon"),
            new(11, "Numemon"),
            new(12, "MetalGreymon"),
            new(13, "Mamemon"),
            new(14, "Monzaemon"),
            new(15, "Punimon"),
            new(16, "Tsunomon"),
            new(17, "Gabumon"),
            new(18, "Elecmon"),
            new(19, "Kabuterimon"),
            new(20, "Angemon"),
            new(21, "Birdramon"),
            new(22, "Garurumon"),
            new(23, "Frigimon"),
            new(24, "Whamon"),
            new(25, "Vegiemon"),
            new(26, "SkullGreymon"),
            new(27, "MetalMamemon"),
            new(28, "Vademon"),
            new(29, "Poyomon"),
            new(30, "Tokomon"),
            new(31, "Patamon"),
            new(32, "Kunemon"),
            new(33, "Unimon"),
            new(34, "Ogremon"),
            new(35, "Shellmon"),
            new(36, "Centarumon"),
            new(37, "Bakemon"),
            new(38, "Drimogemon"),
            new(39, "Sukamon"),
            new(40, "Andromon"),
            new(41, "Giromon"),
            new(42, "Etemon"),
            new(43, "Yuramon"),
            new(44, "Tanemon"),
            new(45, "Biyomon"),
            new(46, "Palmon"),
            new(47, "Monochromon"),
            new(48, "Leomon"),
            new(49, "Coelamon"),
            new(50, "Kokatorimon"),
            new(51, "Kuwagamon"),
            new(52, "Mojyamon"),
            new(53, "Nanimon"),
            new(54, "Megadramon"),
            new(55, "Piximon"),
            new(56, "Digitamamon"),
            new(57, "Penguinmon"),
            new(58, "Ninjamon"),
            new(59, "Phoenixmon"),
            new(60, "HerculesKabuterimon"),
            new(61, "MegaSeadramon"),
            new(63, "Panjyamon"),
            new(64, "Gigadramon"),
            new(65, "MetalEtemon"),
            new(65288, "Brachiomon"),
            new(65304, "Tekkamon"),
            new(65391, "RedVegiemon"),
            new(65396, "Gotsumon"),
            new(65420, "IceDevimon")
        }
        .OrderBy(target => target.Value == NO_EVOLUTION_VALUE ? 0 : 1)
        .ThenBy(target => target.Name, StringComparer.Ordinal)
    ];
}
