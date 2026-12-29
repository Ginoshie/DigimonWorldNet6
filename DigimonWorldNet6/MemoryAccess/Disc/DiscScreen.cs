namespace MemoryAccess.Disc;

/// <summary>A screen of the game that is on the disc.</summary>
/// <param name="Place">The same for all versions of one screen, see <see cref="ScreenPlace"/>.</param>
public sealed record DiscScreen(byte Id, string AreaName, string Place)
{
    private const string DIGIMON_CURLING = "Digimon Curling";
    private const string FREEZELAND = "Freezeland";

    /// <summary>The area it belongs to. Some screens of an area have a name of their own in the game.</summary>
    public string Area => AreaName switch
    {
        "Kunemon's Bed" or "Coela Point" or "Digimon Bridge" or "Dragon Eye Lake" => "Native Forest",
        "Green Gym" or "Jijimon's house" or "Birdra Transport" or "Arena Lobby" or "Treasure Hunt" or "Item Keeper"
            or "Centar Clinic" or "Restaurant" or "Item Shop" or "Secret Item Shop" or DIGIMON_CURLING => "File City",
        "Costume House" or "Robot House" or "Toy Mansion" => "Toy Town",
        "Drill Tunnel Entrance" or "Drill Tunnel 2nd floor" or "Drill Tunnel 3rd floor" or "Residential Area" or "Underground Pond"
            or "Lava Cave" or "Leomon Ancestor's Cave" => "Drill Tunnel",
        "Mansion Basement" or "Underground Lab" => "Grey Lord's Mansion",
        "Fortress Entrance" => "Ogre Fortress",
        "Great Canyon Entrance" or "Great Canyon Top Area" or "Great Canyon Bridge" or "Great Canyon Bot. Area" or "Monochrome Shop" => "Great Canyon",
        "Mangrove Region" or "Amida Forest" => "Tropical Jungle",
        "Path Thru Mt. Panorama" or "Mt. Panorama Plains" or "Mt. Panorama Spore Area" or "Foot of Mt. Panorama" => "Mt. Panorama",
        "Ancient Dino Region" or "Ancient Glacial Region" or "Ancient Speedy Region" => "Ancient Region",
        "Overdell Cemetery" => "Overdell",
        "Sewer" => "Factorial Town",
        "Volume Villa" => "Geko Swamp",
        "Secret Beach Cave" => FREEZELAND,
        _ => AreaName
    };

    /// <summary>The player can enter the screen for curling from the city and from Freezeland.</summary>
    public bool IsIn(string? area) => Area == area || (AreaName == DIGIMON_CURLING && area == FREEZELAND);
}