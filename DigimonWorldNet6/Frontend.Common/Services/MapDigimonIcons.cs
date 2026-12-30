using DigimonWorld.Frontend.Common.Models;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Frontend.Common.Services;

namespace DigimonWorld.Frontend.Common.Services;

/// <summary>
/// Finds the icon of a Digimon by the name the game gives it.
/// </summary>
public static class MapDigimonIcons
{
    private static readonly Dictionary<string, string?> _paths = [];

    /// <returns>Null when there is no icon, like for a Digimon that a mod adds.</returns>
    public static string? Find(string digimonName)
    {
        if (!_paths.TryGetValue(digimonName, out string? path))
        {
            string name = digimonName == "H-Kabuterimon" ? "HerculesKabuterimon" : digimonName;
            path = new[] { ImagePath.DigimonIcon(name), ImagePath.WildDigimonIcon(name) }
                .Select(icon => UiPlatform.ImageRoot + icon)
                .FirstOrDefault(UiPlatform.ImageExists);
            _paths[digimonName] = path;
        }

        return path;
    }
}