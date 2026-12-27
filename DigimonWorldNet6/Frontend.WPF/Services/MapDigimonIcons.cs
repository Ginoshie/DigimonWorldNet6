using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using DigimonWorld.Frontend.Common.Services;

namespace DigimonWorld.Frontend.WPF.Services;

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
                .Select(icon => "/Frontend.WPF;component/" + icon)
                .FirstOrDefault(Exists);
            _paths[digimonName] = path;
        }

        return path;
    }

    private static bool Exists(string path)
    {
        try
        {
            using Stream stream = Application.GetResourceStream(new Uri(path, UriKind.Relative))!.Stream;

            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}