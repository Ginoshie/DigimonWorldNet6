using DigimonWorld.Frontend.Common.Models;
using System.Collections.ObjectModel;
using System.Linq;
using DigimonWorld.Frontend.Common.Services;
using Shared.Enums;

namespace DigimonWorld.Frontend.Common.Services;

public static class DigimonIconFactory
{
    public static ObservableCollection<DigimonIcon> Create(params DigimonName[] digimon) =>
        new(
            digimon.Select(d =>
                new DigimonIcon(d, IconPath(d)))
        );

    public static DigimonIcon Create(DigimonName digimon) =>
        new(digimon, IconPath(digimon));

    private static string IconPath(DigimonName name) =>
        UiPlatform.ImageRoot + ImagePath.DigimonIcon(name.ToString());
}
