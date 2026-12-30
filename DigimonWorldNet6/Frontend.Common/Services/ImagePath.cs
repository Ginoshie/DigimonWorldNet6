using DigimonWorld.Frontend.Common.Models;
namespace DigimonWorld.Frontend.Common.Services;

/// <summary>
/// Where the shared images are, relative to the folder a frontend serves them from.
/// </summary>
public static class ImagePath
{
    public static string DigimonIcon(string digimonName) => $"Images/Icons/Digimon/{digimonName.ToLowerInvariant()}-icon.png";

    /// <summary>A Digimon that cannot be raised.</summary>
    public static string WildDigimonIcon(string digimonName) => $"Images/Icons/Digimon/Wild/{digimonName.ToLowerInvariant()}-icon.png";

    /// <summary>The icon the game draws for an item. Vice gives the Weird Slime other colors than the item it replaces.</summary>
    public static string ItemIcon(byte id, string name) => name == "Weird Slime" ? "Images/Icons/Items/ById/126-weird-slime.png" : $"Images/Icons/Items/ById/{id}.png";

    /// <summary>The smaller copy for the website. The desktop app uses the original in Images/Digimon.</summary>
    public static string DigimonArt(string digimonName) => $"Images/Web/Digimon/{digimonName}.webp";
}