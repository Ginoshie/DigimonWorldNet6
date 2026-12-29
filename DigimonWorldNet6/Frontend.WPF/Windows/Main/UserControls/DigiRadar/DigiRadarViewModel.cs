using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Services;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiMap;
using MemoryAccess;
using MemoryAccess.MemoryValues.World;
using Shared.Configuration;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

public sealed class DigiRadarViewModel : BaseViewModel, INarratedPage, IDisposable
{
    // Wider than this does not fit next to the lists.
    private const double MAXIMUM_MAP_WIDTH = 550;
    private const double MAXIMUM_MAP_HEIGHT = 450;

    private readonly CompositeDisposable _disposables;

    private int[] _mapPixels = [];
    private byte? _mapScreen;
    private HashSet<string> _namesOnScreen = [];
    private List<Point> _chargeCorners = [];
    // Who was on this screen a moment ago, and who left it since the player entered.
    private IReadOnlyList<MapDigimon> _lastDigimon = [];
    private List<MapDigimon> _goneDigimon = [];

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

    public MapLabelsViewModelComponent Labels { get; } = new();

    public MapPlayerViewModelComponent Player { get; } = new();

    /// <summary>The places that several Digimon share, with their icons around them.</summary>
    public IReadOnlyList<SharedSpot> Spots
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public IReadOnlyList<DigimonMarker> DigimonMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>Where the Digimon charge at the player. Without their routes, because the player sees them walk.</summary>
    public IReadOnlyList<DigimonMovement> ChargeAreas
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public AndromonNarratorViewModelComponent Andromon { get; } = new();

    /// <summary>The spots where nothing lies right now.</summary>
    public IReadOnlyList<MapMarker> PossibleMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    private void Update()
    {
        Player.IsShown = Config.ShowPlayer;

        if (!LiveMemoryReader.Instance.Connected)
        {
            Andromon.Say(AndromonMapNarratorText.DIGI_RADAR_NOT_CONNECTED_TEXT);
            Title = string.Empty;
            Message = string.Empty;
            UpdateItems([], []);
            _namesOnScreen = [];
            UpdateDigimon(CreateRows(ScreenDigimon.Empty));
            UpdateMap(ScreenPicture.Empty, [], [], CreateRows(ScreenDigimon.Empty));
            return;
        }

        if (Config.ShowChargeAreas)
        {
            Andromon.Say(AndromonMapNarratorText.DIGI_RADAR_TEXT);
        } else
        {
            Andromon.Hide();
        }

        MemoryAccess.MemoryValues.World.ItemSpawns itemSpawns = LiveMemoryReader.Instance.ItemSpawns;
        ScreenPicture picture = LiveMemoryReader.Instance.ScreenMap.Picture;

        Title = string.IsNullOrEmpty(itemSpawns.AreaName) ? "Digi-Radar" : itemSpawns.AreaName;
        IReadOnlyList<ItemSpot> itemsOnScreen = Config.ShowItems ? itemSpawns.ItemsOnScreen : [];
        UpdateItems(itemsOnScreen, Config.ShowItems ? itemSpawns.PossibleItems : []);
        _namesOnScreen = picture.NamesOnScreen;
        ScreenRows rows = CreateRows(LiveMemoryReader.Instance.ScreenDigimon);
        UpdateDigimon(rows);

        // The items of a new screen are there before its picture. They have no place on the previous picture.
        bool itemsAreOnPicture = Config.ShowItems && itemSpawns.Screen == picture.Screen;
        UpdateMap(picture, itemsAreOnPicture ? itemsOnScreen : [], itemsAreOnPicture ? itemSpawns.PossibleSpots : [], rows);

        // What the user hides is still there.
        bool isEmpty = itemSpawns.ItemsOnScreen.Count + itemSpawns.PossibleItems.Count == 0 && rows.IsEmpty;
        Message = isEmpty ? "No items or Digimon on this screen." : string.Empty;
    }

    // This happens many times per second, so the lists are only made again when they can be different.
    private void UpdateMovement()
    {
        ScreenPicture picture = LiveMemoryReader.Instance.ScreenMap.Picture;

        if (picture.Pixels != _mapPixels || picture.Screen != _mapScreen || !_namesOnScreen.SetEquals(picture.NamesOnScreen))
        {
            Update();
            return;
        }

        UpdatePositions(picture, CreateRows(LiveMemoryReader.Instance.ScreenDigimon));
    }

    private void UpdateItems(IReadOnlyList<ItemSpot> itemsOnScreen, IReadOnlyList<PossibleItem> possibleItems)
    {
        Items = ScreenRows.KeepIfSame(Items, ScreenRows.CreateItems(itemsOnScreen, possibleItems, Config));
        ItemsHeader = Items.Count == 0 ? string.Empty : "Items";
    }

    private void UpdateDigimon(ScreenRows rows)
    {
        Recruits = ScreenRows.KeepIfSame(Recruits, rows.CreateRecruits());
        RecruitsHeader = Recruits.Count == 0 ? string.Empty : "Recruits";
        Enemies = ScreenRows.KeepIfSame(Enemies, rows.CreateEnemies());
        EnemiesHeader = Enemies.Count == 0 ? string.Empty : "Enemies";
        Residents = ScreenRows.KeepIfSame(Residents, rows.CreateResidents());
        ResidentsHeader = Residents.Count == 0 ? string.Empty : "Residents";
    }

    private ScreenRows CreateRows(ScreenDigimon screenDigimon) => new(screenDigimon.Spawns, screenDigimon.Recruits, screenDigimon.Residents, screenDigimon.Moves, _namesOnScreen, Config);

    private void UpdateMap(ScreenPicture map, IReadOnlyList<ItemSpot> itemsOnScreen, IReadOnlyList<ItemSpot> possibleItems, ScreenRows rows)
    {
        if (_mapScreen != map.Screen || map.Width == 0)
        {
            _mapScreen = map.Screen;
            _lastDigimon = [];
            _goneDigimon = [];
        }

        if (map.Width == 0)
        {
            _mapPixels = [];
            Map = null;
            ShowChargeAreas([]);
            Spots = [];
            DigimonMarkers = [];
            MarkersOnScreen = [];
            PossibleMarkers = [];
            Labels.SetItems([], false);
            Labels.Place([], 0, 0);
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

        List<ItemSpot> freeSpots = possibleItems.Where(possible => !itemsOnScreen.Any(item => item.TileX == possible.TileX && item.TileY == possible.TileY)).ToList();
        MarkersOnScreen = ScreenRows.KeepIfSame(MarkersOnScreen, CreateMarkers(itemsOnScreen, spot => spot.Item.Name));
        PossibleMarkers = ScreenRows.KeepIfSame(PossibleMarkers, CreateMarkers(freeSpots, spot => Config.ShowPercentages ? $"{spot.Item.Name} ({ScreenRows.ToPercentage(spot.Chance)})" : spot.Item.Name));
        Labels.SetItems(itemsOnScreen.Concat(freeSpots).Select(spot => (spot.Item.Name, Position: ToMap(spot))).Select(item => (item.Name, item.Position.X, item.Position.Y)), Config.ShowItemLabels);
        UpdatePositions(map, rows);

        List<MapMarker> CreateMarkers(IEnumerable<ItemSpot> spots, Func<ItemSpot, string> getName) => spots
            .GroupBy(spot => (spot.TileX, spot.TileY))
            .Select(group => new MapMarker(group.First().Item, string.Join(", ", group.Select(getName)), ToMap(group.First()).X, ToMap(group.First()).Y))
            .ToList();

        Point ToMap(ItemSpot spot)
        {
            (double x, double y) = map.GetTilePosition(spot.TileX, spot.TileY);

            return new Point(ScreenRows.KeepOnMap(x * scale, ScreenRows.ITEM_ICON_SIZE, MapWidth), ScreenRows.KeepOnMap(y * scale, ScreenRows.ITEM_ICON_SIZE, MapHeight));
        }
    }

    private void UpdatePositions(ScreenPicture map, ScreenRows rows)
    {
        if (map.Width == 0)
        {
            return;
        }

        double scale = MapWidth / map.Width;
        FollowDigimon(map.Digimon);

        List<MapDigimon> charging = map.Digimon.Where(digimon => Config.ShowChargeAreas && rows.IsShownOnMap(digimon.Name) && digimon.ChargeArea.Corners.Count > 0).ToList();
        (List<(MapDigimon Digimon, double Left, double Top)> digimonOnMap, List<SharedSpot> spots) = rows.FindOnMap(map, map.Digimon.Concat(_goneDigimon), MapWidth, MapHeight);
        Spots = ScreenRows.KeepIfSame(Spots, spots);
        DigimonMarkers = rows.MoveMarkers(DigimonMarkers, digimonOnMap, digimonOnMap.Select(digimon => charging.IndexOf(digimon.Digimon) is >= 0 and var index ? DigimonMovement.GetColor(index) : null).ToList());

        ShowChargeAreas(charging
            .SelectMany(digimon => digimon.ChargeArea.Corners)
            .Select(corner => map.GetPosition(corner.X, corner.Z))
            .Select(position => new Point(position.X * scale, position.Y * scale))
            .ToList());
        Labels.Place(DigimonMarkers, MapWidth, MapHeight, Spots);
        Player.Move(map, MapWidth, MapHeight, DigimonMarkers);
    }

    // A defeated Digimon stays on the map, in the place where the game put it. A scene can move that place, but then there are as many Digimon as before.
    private void FollowDigimon(IReadOnlyList<MapDigimon> digimon)
    {
        _goneDigimon =
        [
            .. _goneDigimon.Where(gone => !digimon.Any(here => IsSame(here, gone))),
            .. _lastDigimon
                .Where(last => !digimon.Any(here => IsSame(here, last)) && digimon.Count(here => here.Name == last.Name) < _lastDigimon.Count(other => other.Name == last.Name))
                .Select(last => new MapDigimon(last.Name, last.ChargeArea.X, last.ChargeArea.Z, last.ChargeArea, true))
        ];
        _lastDigimon = digimon;

        static bool IsSame(MapDigimon first, MapDigimon second) => first.Name == second.Name && first.ChargeArea.X == second.ChargeArea.X && first.ChargeArea.Z == second.ChargeArea.Z;
    }

    // The areas stay in their place, so they are only made again when one of them is different.
    private void ShowChargeAreas(List<Point> corners)
    {
        if (corners.SequenceEqual(_chargeCorners))
        {
            return;
        }

        _chargeCorners = corners;
        ChargeAreas = corners.Chunk(4).Select((area, index) => new DigimonMovement([], new PointCollection(area), DigimonMovement.GetColor(index))).ToList();
    }

    public void SpeakAgain() => Andromon.SpeakAgain();

    public void Dispose()
    {
        _disposables.Dispose();
        Andromon.Dispose();
    }
}