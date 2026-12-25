namespace DigimonWorld.Frontend.Common.Services;

/// <summary>
/// Where the shared images are, relative to the folder a frontend serves them from.
/// </summary>
public static class ImagePath
{
    public static string DigimonIcon(string digimonName) => $"Images/Icons/Digimon/{digimonName.ToLowerInvariant()}-icon.png";

    /// <summary>The smaller copy for the website. The desktop app uses the original in Images/Digimon.</summary>
    public static string DigimonArt(string digimonName) => $"Images/Web/Digimon/{digimonName}.webp";
}