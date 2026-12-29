using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Services;
using MemoryAccess.MemoryValues.World;
using Shared.Configuration;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>
/// Makes the lists of what is on a screen. The Digi-Radar has them for the screen the player is on, the Digi-Map for any screen.
/// </summary>
/// <param name="namesOnScreen">The Digimon that are there right now.</param>
/// <param name="config">The settings of the page.</param>
/// <param name="hasEverything">Whether the rows have what can ever be there. Otherwise a recruit that has joined is gone, so its time and moves are left out.</param>
public sealed class ScreenRows(IReadOnlyList<DigimonSpawn> spawns, IReadOnlyList<Recruit> recruits, IReadOnlyList<DigimonSpawn> residents, IReadOnlyList<EnemyMove> moves, IReadOnlySet<string> namesOnScreen, ScreenConfig config, bool hasEverything = false)
{
    public const double DIGIMON_ICON_SIZE = 34;
    public const double ITEM_ICON_SIZE = 26;

    // A Digimon that is just outside the picture is shown at its edge. The game puts the ones that are not there further away.
    private const double MAXIMUM_OUTSIDE = 64;

    /// <summary>For a Digimon that is defeated or recruited, and for an item that does not lie there. The same as in the lists.</summary>
    public const double NOT_HERE_OPACITY = 0.5;

    /// <summary>What the user hides still counts.</summary>
    public bool IsEmpty => recruits.Count + residents.Count == 0 && !spawns.Any(spawn => spawn.IsEnemy);

    public List<DigimonRow> CreateRecruits() => recruits
        .Where(_ => config.ShowRecruits)
        .Select(recruit => CreateRow(recruit.Name, GetDetails(recruit), recruit.Fights && (hasEverything || recruit.IsRecruited != true) || IsEnemy(recruit.Name)) with { Name = ToRecruitName(recruit.Name) })
        .ToList();

    public List<DigimonRow> CreateEnemies() => spawns
        .Where(spawn => config.ShowEnemies && spawn.IsEnemy && !IsRecruit(spawn.Name))
        // The script gives another order for the possible progress than for that of the player, so by name it is the same on both pages.
        .OrderBy(spawn => spawn.Name, StringComparer.Ordinal)
        .Select(spawn => CreateRow(spawn.Name, ToTimeText(spawn), true))
        .ToList();

    public List<DigimonRow> CreateResidents() => residents
        .Where(spawn => config.ShowResidents && !IsRecruit(spawn.Name))
        .OrderBy(spawn => spawn.Name, StringComparer.Ordinal)
        .Select(spawn => CreateRow(spawn.Name, ToTimeText(spawn), false))
        .ToList();

    /// <summary>The items that are here now, followed by the ones that can only appear.</summary>
    public static List<ItemRow> CreateItems(IReadOnlyList<ItemSpot> itemsOnScreen, IReadOnlyList<PossibleItem> possibleItems, ScreenConfig config)
    {
        Dictionary<Item, string> chances = possibleItems.ToDictionary(item => item.Item, item => ToItemChance(item.Chance, config));
        List<ItemRow> itemsHere = itemsOnScreen
            .GroupBy(spot => spot.Item)
            .Select(group => new ItemRow(group.Key, $"{group.Count()}x {group.Key.Name}", chances.GetValueOrDefault(group.Key, string.Empty), true))
            .ToList();

        return
        [
            .. itemsHere,
            .. possibleItems
                .Where(possible => itemsHere.All(row => row.Item != possible.Item))
                .Select(possible => new ItemRow(possible.Item, possible.Item.Name, chances[possible.Item], false))
        ];
    }

    /// <returns>The Digimon that are on the map, with the place of their icon.</returns>
    /// <returns>Also the spots that several Digimon share. Only the ones that are not there make room for each other, because the others are where they are.</returns>
    public (List<(MapDigimon Digimon, double Left, double Top)> Digimon, List<SharedSpot> Spots) FindOnMap(ScreenPicture picture, IEnumerable<MapDigimon> digimonOnScreen, double mapWidth, double mapHeight)
    {
        List<(MapDigimon Digimon, Point Position)> digimonOnMap = digimonOnScreen
            .Where(digimon => IsShownOnMap(digimon.Name))
            .Select(digimon => (digimon, Position: picture.GetPosition(digimon)))
            .Where(digimon => digimon.Position.X >= -MAXIMUM_OUTSIDE && digimon.Position.X <= picture.Width + MAXIMUM_OUTSIDE && digimon.Position.Y >= -MAXIMUM_OUTSIDE && digimon.Position.Y <= picture.Height + MAXIMUM_OUTSIDE)
            .Select(digimon => (digimon.digimon, new Point(KeepOnMap(digimon.Position.X * mapWidth / picture.Width, DIGIMON_ICON_SIZE, mapWidth), KeepOnMap(digimon.Position.Y * mapHeight / picture.Height, DIGIMON_ICON_SIZE, mapHeight))))
            .ToList();
        List<(MapDigimon Digimon, Point Position)> gone = digimonOnMap.Where(digimon => digimon.Digimon.IsGone).DistinctBy(digimon => (digimon.Digimon.Name, digimon.Position)).ToList();
        (List<Point> icons, List<SharedSpot> spots) = SharedSpots.Spread(gone.Select(digimon => (digimon.Position, true)).ToList(), mapWidth, mapHeight);

        return (digimonOnMap.Where(digimon => !digimon.Digimon.IsGone).Concat(gone.Select((digimon, index) => (digimon.Digimon, icons[index]))).Select(digimon => (digimon.Item1, digimon.Item2.X, digimon.Item2.Y)).ToList(), spots);
    }

    /// <returns>The same markers in their new places, because making them again for every step is slow. New ones when there are other Digimon.</returns>
    public IReadOnlyList<DigimonMarker> MoveMarkers(IReadOnlyList<DigimonMarker> markers, IReadOnlyList<(MapDigimon Digimon, double Left, double Top)> digimonOnMap, IReadOnlyList<Brush?> colors)
    {
        List<MapLabel> labels = digimonOnMap.Select(digimon => CreateLabel(digimon.Digimon.Name, digimon.Digimon.ChargeArea.FollowsPlayer, isGone: digimon.Digimon.IsGone)).ToList();

        if (!labels.Select(label => (label.Text, label.Opacity)).SequenceEqual(markers.Select(marker => (marker.Label.Text, marker.Label.Opacity))))
        {
            markers = labels.Select((label, index) => new DigimonMarker(label, MapDigimonIcons.Find(digimonOnMap[index].Digimon.Name)) { StandsStill = digimonOnMap[index].Digimon.IsGone }).ToList();
        }

        for (int index = 0; index < markers.Count; index++)
        {
            markers[index].Left = digimonOnMap[index].Left;
            markers[index].Top = digimonOnMap[index].Top;
            markers[index].Label.IsShown = labels[index].IsShown;
            markers[index].Label.Color = colors[index];
        }

        return markers;
    }

    /// <summary>Whether a Digimon is on the map. Every friendly one that is not a recruit counts as a resident there.</summary>
    public bool IsShownOnMap(string name)
    {
        if (IsRecruit(name))
        {
            return config.ShowRecruits;
        }

        return IsEnemy(name) ? config.ShowEnemies : config.ShowResidents;
    }

    private string ToMapName(string name) => IsRecruit(name) ? ToRecruitName(name) : name;

    /// <summary>The label of a Digimon on the map, which the settings can hide.</summary>
    public MapLabel CreateLabel(string name, bool followsPlayer, double chance = 1, bool isGone = false)
    {
        string key = ToMapName(name);
        string text = chance < 1 && config.ShowPercentages ? $"{key} ({ToPercentage(chance)})" : key;

        return new MapLabel(key, followsPlayer && !isGone ? $"{text} (follows you)" : text) { IconSize = DIGIMON_ICON_SIZE, Opacity = isGone ? NOT_HERE_OPACITY : 1, IsShown = IsLabelShown(name) };
    }

    private bool IsLabelShown(string name)
    {
        if (IsRecruit(name))
        {
            return config.ShowRecruitLabels;
        }

        return IsEnemy(name) ? config.ShowEnemyLabels : config.ShowResidentLabels;
    }

    /// <summary>Moves an icon that is over the edge of the map, or just outside it, so it is completely on the map.</summary>
    public static double KeepOnMap(double middle, double iconSize, double mapSize) => Math.Clamp(middle, iconSize / 2, Math.Max(iconSize / 2, mapSize - iconSize / 2));

    public static string ToItemChance(double chance, ScreenConfig config) => config.ShowPercentages ? ToPercentage(chance) : string.Empty;

    public static string ToPercentage(double chance) => chance < 0.01 ? "<1%" : $"{Math.Round(chance * 100)}%";

    /// <summary>A new list would close the open tooltip, scroll back to the top, and stop the label that flashes.</summary>
    public static IReadOnlyList<T> KeepIfSame<T>(IReadOnlyList<T> current, IReadOnlyList<T> updated) => updated.SequenceEqual(current) ? current : updated;

    private static string ToRecruitName(string name) => $"* {name} *";

    private string ToTimeText(DigimonSpawn spawn) => spawn.Chance < 1 ? ToChanceText(spawn) : HoursText.Create(spawn.Hours);

    private string ToChanceText(DigimonSpawn spawn) => (HoursText.Create(spawn.Hours), config.ShowPercentages) switch
    {
        (HoursText.ALL_DAY, true) => ToPercentage(spawn.Chance) + " chance",
        (HoursText.ALL_DAY, false) => "Not always here",
        (var hours, true) => $"{ToPercentage(spawn.Chance)}, {hours}",
        (var hours, false) => hours
    };

    private bool IsRecruit(string name) => recruits.Any(recruit => recruit.Name == name);

    private bool IsEnemy(string name) => spawns.Any(spawn => spawn.IsEnemy && spawn.Name == name);

    private string GetDetails(Recruit recruit)
    {
        string? time = spawns.FirstOrDefault(spawn => spawn.Name == recruit.Name) switch
        {
            { Chance: < 1 } spawn => ToChanceText(spawn),
            { } spawn when HoursText.Create(spawn.Hours) is var hours && hours != HoursText.ALL_DAY => hours,
            _ => null
        };

        return recruit.IsRecruited switch
        {
            true => hasEverything && time != null ? $"Recruited, {time}" : "Recruited",
            false when !recruit.IsAvailable => "Not available now",
            false => time ?? "Not recruited",
            null => time ?? "Can be recruited"
        };
    }

    private DigimonRow CreateRow(string name, string details, bool fights) => new(
        name,
        MapDigimonIcons.Find(name),
        details,
        namesOnScreen.Contains(name),
        fights ? moves.Where(move => move.Digimon == name && (move.Status == MoveStatus.CannotLearn ? config.ShowUnlearnableMoves : config.ShowLearnableMoves)).ToList() : []);
}