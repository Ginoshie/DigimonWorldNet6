using System.Collections.Generic;
using System.Linq;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;

namespace DigimonWorld.Frontend.Common.Constants;

/// <summary>
/// The order in which Digimon are shown to pick from. Which of them are in the game comes from <see cref="DigimonTypes"/>.
/// </summary>
public static class DigimonDisplayOrder
{
    private static readonly DigimonName[] _order =
    [
        // Fresh
        DigimonName.Botamon,
        DigimonName.Poyomon,
        DigimonName.Punimon,
        DigimonName.Yuramon,

        // In-Training
        DigimonName.Koromon,
        DigimonName.Tokomon,
        DigimonName.Tsunomon,
        DigimonName.Tanemon,

        // Rookie
        DigimonName.Agumon,
        DigimonName.Gabumon,
        DigimonName.Patamon,
        DigimonName.Elecmon,
        DigimonName.Biyomon,
        DigimonName.Kunemon,
        DigimonName.Palmon,
        DigimonName.Betamon,
        DigimonName.Penguinmon,

        // Champion
        DigimonName.Greymon,
        DigimonName.Monochromon,
        DigimonName.Ogremon,
        DigimonName.Airdramon,
        DigimonName.Kuwagamon,
        DigimonName.Whamon,
        DigimonName.Frigimon,
        DigimonName.Nanimon,
        DigimonName.Meramon,
        DigimonName.Drimogemon,
        DigimonName.Leomon,
        DigimonName.Kokatorimon,
        DigimonName.Vegiemon,
        DigimonName.Shellmon,
        DigimonName.Mojyamon,
        DigimonName.Birdramon,
        DigimonName.Tyrannomon,
        DigimonName.Angemon,
        DigimonName.Unimon,
        DigimonName.Ninjamon,
        DigimonName.Coelamon,
        DigimonName.Numemon,
        DigimonName.Centarumon,
        DigimonName.Devimon,
        DigimonName.Bakemon,
        DigimonName.Kabuterimon,
        DigimonName.Seadramon,
        DigimonName.Garurumon,
        DigimonName.Sukamon,
        DigimonName.Panjyamon,

        // Ultimate
        DigimonName.MetalGreymon,
        DigimonName.SkullGreymon,
        DigimonName.Giromon,
        DigimonName.HerculesKabuterimon,
        DigimonName.MetalMamemon,
        DigimonName.MegaSeadramon,
        DigimonName.Vademon,
        DigimonName.Etemon,
        DigimonName.Andromon,
        DigimonName.Megadramon,
        DigimonName.Phoenixmon,
        DigimonName.Piximon,
        DigimonName.Mamemon,
        DigimonName.Monzaemon,
        DigimonName.Digitamamon,
        DigimonName.Weregarurumon,
        DigimonName.Gigadramon,
        DigimonName.MetalEtemon,
        DigimonName.Machinedramon,
        DigimonName.Myotismon
    ];

    public static DigimonName[] Get(GameVariant variant, EvolutionStage stage)
    {
        HashSet<DigimonName> inGame = DigimonTypes.Get(variant).ToHashSet();

        return _order.Where(digimon => inGame.Contains(digimon) && digimon.EvolutionStage() == stage).ToArray();
    }
}
