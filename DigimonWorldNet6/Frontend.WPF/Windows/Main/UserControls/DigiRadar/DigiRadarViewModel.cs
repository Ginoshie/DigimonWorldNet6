using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Services;
using MemoryAccess;
using MemoryAccess.MemoryValues.World;
using Shared.Configuration;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

public sealed class DigiRadarViewModel : BaseViewModel, IDisposable
{
    // Wider than this does not fit next to the lists.
    private const double MAXIMUM_MAP_WIDTH = 570;
    private const double MAXIMUM_MAP_HEIGHT = 450;

    private const double ICON_SIZE = 34;
    private const double NAME_HEIGHT = 17;

    private readonly CompositeDisposable _disposables;

    private int[] _mapPixels = [];
    private byte? _mapScreen;
    private HashSet<string> _namesOnScreen = [];

    public DigiRadarViewModel()
    {
        SynchronizationContext uiSynchronizationContext = SynchronizationContext.Current!;

        _disposables = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorConnectedObservable.Select(_ => Unit.Default)
                .Merge(EmulatorLinkEventHub.ItemSpawnsSynchronizedObservable)
                .Merge(EmulatorLinkEventHub.ScreenDigimonSynchronizedObservable)
                .Merge(UserConfigurationManager.CurrentDigiRadarConfig.Skip(1).Select(_ => Unit.Default))
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => Update()),
            EmulatorLinkEventHub.ScreenMapSynchronizedObservable
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => UpdateMovement()));

        Update();
    }

    private static DigiRadarConfig Config => UserConfigurationManager.DigiRadarConfig;

    /// <summary>The title is above the map while connected, also when a screen is loading and there is no map for a moment.</summary>
    public bool IsConnected
    {
        get;
        private set => SetField(ref field, value);
    }

    public string Title
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>Empty when there is something to show.</summary>
    public string Message
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public string ResidentsHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>The Digimon that live in the city and can be on this screen.</summary>
    public IReadOnlyList<DigimonRow> Residents
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string ItemsHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>The items that are here now, followed by the ones that can only appear.</summary>
    public IReadOnlyList<ItemRow> Items
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string RecruitsHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public IReadOnlyList<DigimonRow> Recruits
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string EnemiesHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>Also the ones that are only here at another time.</summary>
    public IReadOnlyList<DigimonRow> Enemies
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>Null when there is no picture of the screen.</summary>
    public BitmapSource? Map
    {
        get;
        private set => SetField(ref field, value);
    }

    public double MapWidth
    {
        get;
        private set => SetField(ref field, value);
    }

    public double MapHeight
    {
        get;
        private set => SetField(ref field, value);
    }

    public IReadOnlyList<MapMarker> MarkersOnScreen
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public bool NamesAreShown
    {
        get;
        private set => SetField(ref field, value);
    } = Config.ShowNames;

    public bool PlayerIsShown
    {
        get;
        private set => SetField(ref field, value);
    } = Config.ShowPlayer;

    /// <summary>Lower when a Digimon stands behind the player.</summary>
    public double PlayerOpacity
    {
        get;
        private set => SetField(ref field, value);
    } = 1;

    public double PlayerLeft
    {
        get;
        private set => SetField(ref field, value);
    }

    public double PlayerTop
    {
        get;
        private set => SetField(ref field, value);
    }

    public IReadOnlyList<DigimonMarker> DigimonMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>The spots where nothing lies right now.</summary>
    public IReadOnlyList<MapMarker> PossibleMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    private void Update()
    {
        PlayerIsShown = Config.ShowPlayer;
        NamesAreShown = Config.ShowNames;

        IsConnected = LiveMemoryReader.Instance.Connected;

        if (!IsConnected)
        {
            Title = "Digi-Radar";
            Message = "Connect to an emulator to see what is on the screen you are on.";
            UpdateItems([], []);
            UpdateDigimon(ScreenDigimon.Empty, []);
            UpdateMap(ScreenPicture.Empty, [], [], ScreenDigimon.Empty);
            return;
        }

        MemoryAccess.MemoryValues.World.ItemSpawns itemSpawns = LiveMemoryReader.Instance.ItemSpawns;
        ScreenPicture picture = LiveMemoryReader.Instance.ScreenMap.Picture;

        Title = string.IsNullOrEmpty(itemSpawns.AreaName) ? "Digi-Radar" : itemSpawns.AreaName;
        IReadOnlyList<ItemSpot> itemsOnScreen = Config.ShowItems ? itemSpawns.ItemsOnScreen : [];
        UpdateItems(itemsOnScreen, Config.ShowItems ? itemSpawns.PossibleItems : []);
        ScreenDigimon screenDigimon = LiveMemoryReader.Instance.ScreenDigimon;
        _namesOnScreen = picture.Digimon.Select(digimon => digimon.Name).ToHashSet();
        UpdateDigimon(screenDigimon, _namesOnScreen);

        // The items of a new screen are there before its picture. They have no place on the previous picture.
        bool itemsAreOnPicture = Config.ShowItems && itemSpawns.Screen == picture.Screen;
        UpdateMap(picture, itemsAreOnPicture ? itemsOnScreen : [], itemsAreOnPicture ? itemSpawns.PossibleSpots : [], screenDigimon);

        // What the user hides is still there.
        bool isEmpty = itemSpawns.ItemsOnScreen.Count + itemSpawns.PossibleItems.Count + screenDigimon.Recruits.Count + screenDigimon.Residents.Count == 0 && !screenDigimon.Spawns.Any(spawn => spawn.IsEnemy);
        Message = isEmpty ? "There is nothing to find here." : string.Empty;
    }

    // This happens many times per second, so the lists are only made again when they can be different.
    private void UpdateMovement()
    {
        ScreenPicture picture = LiveMemoryReader.Instance.ScreenMap.Picture;

        if (picture.Pixels != _mapPixels || picture.Screen != _mapScreen || !_namesOnScreen.SetEquals(picture.Digimon.Select(digimon => digimon.Name)))
        {
            Update();
            return;
        }

        UpdatePositions(picture, LiveMemoryReader.Instance.ScreenDigimon);
    }

    private void UpdateItems(IReadOnlyList<ItemSpot> itemsOnScreen, IReadOnlyList<PossibleItem> possibleItems)
    {
        Dictionary<Item, string> chances = possibleItems.ToDictionary(item => item.Item, item => ToItemChance(item.Chance));
        List<ItemRow> itemsHere = itemsOnScreen
            .GroupBy(spot => spot.Item)
            .Select(group => new ItemRow(group.Key, $"{group.Count()}x {group.Key.Name}", chances.GetValueOrDefault(group.Key, string.Empty), true))
            .ToList();

        Items = KeepIfSame(Items,
        [
            .. itemsHere,
            .. possibleItems
                .Where(possible => itemsHere.All(row => row.Item != possible.Item))
                .Select(possible => new ItemRow(possible.Item, possible.Item.Name, ToItemChance(possible.Chance), false))
        ]);
        ItemsHeader = Items.Count == 0 ? string.Empty : "Items";

        string ToItemChance(double chance) => Config.ShowPercentages ? ToPercentage(chance) : string.Empty;
    }

    private void UpdateDigimon(ScreenDigimon screenDigimon, HashSet<string> namesOnScreen)
    {
        Recruits = KeepIfSame(Recruits, screenDigimon.Recruits.Where(_ => Config.ShowRecruits).Select(recruit => CreateRow(recruit.Name, GetDetails(recruit), recruit is { Fights: true, IsRecruited: false } || screenDigimon.Spawns.Any(spawn => spawn.IsEnemy && spawn.Name == recruit.Name)) with { Name = ToRecruitName(recruit.Name) }).ToList());
        RecruitsHeader = Recruits.Count == 0 ? string.Empty : "Recruits";
        Enemies = KeepIfSame(Enemies, screenDigimon.Spawns
            .Where(spawn => Config.ShowEnemies && spawn.IsEnemy && screenDigimon.Recruits.All(recruit => recruit.Name != spawn.Name))
            .Select(spawn => CreateRow(spawn.Name, ToTimeText(spawn), true))
            .ToList());
        EnemiesHeader = Enemies.Count == 0 ? string.Empty : "Enemies";
        Residents = KeepIfSame(Residents, screenDigimon.Residents
            .Where(spawn => Config.ShowResidents && screenDigimon.Recruits.All(recruit => recruit.Name != spawn.Name))
            .Select(spawn => CreateRow(spawn.Name, ToTimeText(spawn), false))
            .ToList());
        ResidentsHeader = Residents.Count == 0 ? string.Empty : "Residents";

        string GetDetails(Recruit recruit)
        {
            if (recruit.IsRecruited)
            {
                return "Recruited";
            }

            return screenDigimon.Spawns.FirstOrDefault(spawn => spawn.Name == recruit.Name) switch
            {
                { Chance: < 1 } spawn => ToChanceText(spawn),
                { } spawn when HoursText.Create(spawn.Hours) is var hours && hours != HoursText.ALL_DAY => "Here " + hours,
                _ => "Not recruited"
            };
        }

        string ToTimeText(DigimonSpawn spawn) => spawn.Chance < 1 ? ToChanceText(spawn) : HoursText.Create(spawn.Hours);

        string ToChanceText(DigimonSpawn spawn) => (HoursText.Create(spawn.Hours), Config.ShowPercentages) switch
        {
            (HoursText.ALL_DAY, true) => ToPercentage(spawn.Chance) + " chance",
            (HoursText.ALL_DAY, false) => "Sometimes here",
            (var hours, true) => $"{ToPercentage(spawn.Chance)}, {hours}",
            (var hours, false) => hours
        };

        DigimonRow CreateRow(string name, string details, bool fights) => new(
            name,
            MapDigimonIcons.Find(name),
            details,
            namesOnScreen.Contains(name),
            fights ? screenDigimon.Moves.Where(move => move.Digimon == name && (move.Status == MoveStatus.CannotLearn ? Config.ShowUnlearnableMoves : Config.ShowLearnableMoves)).ToList() : []);
    }

    private void UpdateMap(ScreenPicture map, IReadOnlyList<ItemSpot> itemsOnScreen, IReadOnlyList<ItemSpot> possibleItems, ScreenDigimon screenDigimon)
    {
        _mapScreen = map.Screen;

        if (map.Width == 0)
        {
            _mapPixels = [];
            Map = null;
            DigimonMarkers = [];
            MarkersOnScreen = [];
            PossibleMarkers = [];
            return;
        }

        double scale = Math.Min(MAXIMUM_MAP_WIDTH / map.Width, MAXIMUM_MAP_HEIGHT / map.Height);
        MapWidth = map.Width * scale;
        MapHeight = map.Height * scale;

        if (_mapPixels != map.Pixels)
        {
            _mapPixels = map.Pixels;
            Map = BitmapSource.Create(map.Width, map.Height, 96, 96, PixelFormats.Bgra32, null, map.Pixels, map.Width * 4);
        }

        UpdatePositions(map, screenDigimon);
        MarkersOnScreen = KeepIfSame(MarkersOnScreen, CreateMarkers(itemsOnScreen, spot => spot.Item.Name));
        PossibleMarkers = KeepIfSame(PossibleMarkers, CreateMarkers(possibleItems.Where(possible => !itemsOnScreen.Any(item => item.TileX == possible.TileX && item.TileY == possible.TileY)), spot => Config.ShowPercentages ? $"{spot.Item.Name} ({ToPercentage(spot.Chance)})" : spot.Item.Name));

        List<MapMarker> CreateMarkers(IEnumerable<ItemSpot> spots, Func<ItemSpot, string> getName) => spots
            .GroupBy(spot => (spot.TileX, spot.TileY))
            .Select(group =>
            {
                (double x, double y) = map.GetTilePosition(group.Key.TileX, group.Key.TileY);

                return new MapMarker(
                    group.First().Item,
                    string.Join(", ", group.Select(getName)),
                    Math.Clamp(x * scale, 0, MapWidth),
                    Math.Clamp(y * scale, 0, MapHeight));
            })
            .ToList();
    }

    private void UpdatePositions(ScreenPicture map, ScreenDigimon screenDigimon)
    {
        if (map.Width == 0)
        {
            return;
        }

        double scale = MapWidth / map.Width;
        (double playerX, double playerY) = map.GetPlayerPosition();
        PlayerLeft = Math.Clamp(playerX * scale, 0, MapWidth);
        PlayerTop = Math.Clamp(playerY * scale, 0, MapHeight);

        HashSet<string> recruits = screenDigimon.Recruits.Select(recruit => recruit.Name).ToHashSet();
        HashSet<string> enemies = screenDigimon.Spawns.Where(spawn => spawn.IsEnemy).Select(spawn => spawn.Name).ToHashSet();

        List<(string Name, double X, double Y)> digimonOnMap = map.Digimon
            .Where(digimon => IsShown(digimon.Name))
            .Select(digimon => (digimon.Name, Position: map.GetPosition(digimon)))
            .Where(digimon => digimon.Position.X >= 0 && digimon.Position.X <= map.Width && digimon.Position.Y >= 0 && digimon.Position.Y <= map.Height)
            .Select(digimon => (digimon.Name, digimon.Position.X, digimon.Position.Y))
            .ToList();

        List<string> labels = digimonOnMap.Select(digimon => recruits.Contains(digimon.Name) ? ToRecruitName(digimon.Name) : digimon.Name).ToList();

        // The markers move along, because making them again for every step is slow.
        if (!labels.SequenceEqual(DigimonMarkers.Select(marker => marker.Name)))
        {
            DigimonMarkers = digimonOnMap.Select((digimon, index) => new DigimonMarker(labels[index], MapDigimonIcons.Find(digimon.Name))).ToList();
        }

        foreach ((DigimonMarker marker, (string _, double x, double y)) in DigimonMarkers.Zip(digimonOnMap))
        {
            marker.Left = x * scale;
            marker.Top = y * scale;
        }

        UpdateNames();
        PlayerOpacity = DigimonMarkers.Any(marker => Math.Abs(marker.Left - PlayerLeft) < ICON_SIZE * 0.75 && Math.Abs(marker.Top - PlayerTop) < ICON_SIZE * 0.75) ? 0.5 : 1;

        bool IsShown(string name)
        {
            if (recruits.Contains(name))
            {
                return Config.ShowRecruits;
            }

            return enemies.Contains(name) ? Config.ShowEnemies : Config.ShowResidents;
        }
    }

    /// <summary>Every name is below its icon, or below the names that are already there.</summary>
    private void UpdateNames()
    {
        List<DigimonMarker> placed = [];

        foreach (DigimonMarker marker in DigimonMarkers.OrderBy(marker => marker.Top))
        {
            double top = marker.Top + ICON_SIZE / 2;

            foreach (DigimonMarker other in placed.OrderBy(other => other.NameTop))
            {
                bool overlaps = Math.Abs(other.Left - marker.Left) < (GetNameWidth(other) + GetNameWidth(marker)) / 2 && Math.Abs(other.NameTop - top) < NAME_HEIGHT;
                top = overlaps ? other.NameTop + NAME_HEIGHT : top;
            }

            marker.NameTop = top;
            placed.Add(marker);
        }

        static double GetNameWidth(DigimonMarker marker) => marker.Name.Length * 8 + 10;
    }

    private static string ToRecruitName(string name) => $"* {name} *";

    private static string ToPercentage(double chance) => chance < 0.01 ? "<1%" : $"{Math.Round(chance * 100)}%";

    // A new list would close the open tooltip and scroll back to the top.
    private static IReadOnlyList<T> KeepIfSame<T>(IReadOnlyList<T> current, IReadOnlyList<T> updated) => updated.SequenceEqual(current) ? current : updated;

    public void Dispose() => _disposables.Dispose();
}