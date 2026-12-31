using DigimonWorld.Frontend.Common.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess;
using MemoryAccess.Disc;
using MemoryAccess.MemoryValues.World;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>The page with everything that can be on a screen of the game. A frontend only adds how the user chooses a file or an emulator.</summary>
public abstract class DigiRadarViewModelBase : BaseViewModel, INarratedPage, IDisposable
{
    private const int CIRCLE_POINTS = 24;

    // The time that is shown first, because most players start with the Digimon of the day.
    private const int NOON = 12;

    private readonly CompositeDisposable _disposables;

    private GameDisc? _disc;
    // Of all areas. Read once, when the first area is shown.
    private IReadOnlyList<ScreenConnection>? _connections;
    private (GameDisc Disc, IReadOnlyList<ScreenConnection> Connections)? _prepared;
    private ScreenDetails? _details;
    // The Digimon that Movements has.
    private List<DigimonPlace> _movingPlaces = [];
    // The last screen of the player that was shown by the sync, so another choice of the user stays until the player leaves it.
    private byte? _followedScreen;
    // Something changed while another page was open.
    private bool _isOutdated;
    private readonly double _maximumMapWidth;
    private readonly double _maximumMapHeight;

    private int[] _mapPixels = [];
    private int _mapPixelWidth;
    private HashSet<string> _namesOnScreen = [];

    /// <param name="maximumMapWidth">The room for the map on the page.</param>
    /// <param name="maximumMapHeight">The room for the map on the page.</param>
    /// <param name="opensLastDisc">False when the page itself opens the disc of the last time.</param>
    protected DigiRadarViewModelBase(double maximumMapWidth, double maximumMapHeight, bool opensLastDisc = true)
    {
        _maximumMapWidth = maximumMapWidth;
        _maximumMapHeight = maximumMapHeight;

        ShowGameFileCommand = new CommandHandler(ShowGameFile);
        UseEmulatorCommand = new CommandHandler(UseEmulator);
        ShowCurrentScreenCommand = new CommandHandler(ShowCurrentScreen);

        _disposables = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorConnectedObservable.Skip(1).Select(_ => Unit.Default)
                .Merge(EmulatorLinkEventHub.GameProgressSynchronizedObservable)
                .Merge(UserConfigurationManager.CurrentDigiRadarConfig.Skip(1).Select(_ => Unit.Default))
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => UpdateScreen()),
            UserConfigurationManager.CurrentDigiRadarConfig.Skip(1)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => UpdateSync()),
            EmulatorLinkEventHub.EmulatorConnectedObservable
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(UpdateConnection),
            EmulatorLinkEventHub.EmulatorConnectedObservable.Select(_ => Unit.Default)
                .Merge(EmulatorLinkEventHub.ItemSpawnsSynchronizedObservable)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => FollowPlayer()),
            EmulatorLinkEventHub.ScreenMapSynchronizedObservable
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => UpdateMovement()),
            EmulatorLinkEventHub.ItemSpawnsSynchronizedObservable
                .Merge(EmulatorLinkEventHub.ScreenDigimonSynchronizedObservable)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => UpdateNow()));

        if (opensLastDisc && Config.DiscPath is { } path)
        {
            OpenDisc(path);
        } else
        {
            AskForDisc();
        }

        _disposables.Add(EmulatorLinkEventHub.EmulatorConnectedObservable
            .Where(isConnected => isConnected)
            .Select(_ => Config.UsesDiscOfEmulator ? FindDiscOfEmulator() : null)
            .ObserveOn(SynchronizationContext.Current!)
            .Subscribe(UseDiscOfEmulator));
    }

    protected static DigiRadarConfig Config => UserConfigurationManager.DigiRadarConfig;

    public ICommand ShowGameFileCommand { get; }

    /// <summary>Reads the disc that the emulator has open. Without a connection, the user selects the emulator first.</summary>
    public ICommand UseEmulatorCommand { get; }

    /// <summary>Selects the screen the player is on.</summary>
    public ICommand ShowCurrentScreenCommand { get; }

    /// <summary>Whether the page is open. A closed page waits with its updates until the user comes back.</summary>
    public bool IsShown
    {
        get;
        set
        {
            field = value;

            if (value && _isOutdated)
            {
                ReadScreen();
            } else
            {
                UpdateNow();
            }

            FollowPlayer();
        }
    } = true;

    public bool IsConnected
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(ShowsLiveGame));
            OnPropertyChanged(nameof(CanShowCurrentScreen));
            OnPropertyChanged(nameof(EmulatorChoiceText));
            OnPropertyChanged(nameof(EmulatorChoiceButton));
        }
    } = LiveMemoryReader.Instance.Connected;

    /// <summary>A file that the user chose can be of another game than the one in the emulator, so then the page does not use the connection.</summary>
    public bool ShowsLiveGame => IsConnected && Config.UsesDiscOfEmulator;

    public string EmulatorChoiceText => IsConnected ? "Read the map data from the ROM\nthat is open in your emulator." : "Load your save, and your ROM\nis found automatically.";

    public string EmulatorChoiceButton => IsConnected ? "Use emulator" : "Select emulator";

    public bool HasDisc
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(DiscVersion));
            OnPropertyChanged(nameof(DiscPath));
            OnPropertyChanged(nameof(ShowsLiveGame));
            OnPropertyChanged(nameof(CanShowCurrentScreen));
        }
    }

    /// <summary>Why the last file could not be used, and what to do about it.</summary>
    public string DiscProblem { get; private set; } = string.Empty;

    /// <summary>The region and the mod of the game file. Empty without one.</summary>
    public string DiscVersion => _disc == null ? string.Empty : "US version, " + _disc.Variant switch
    {
        GameVariant.Original => "no mod",
        GameVariant.Vice => "Vice",
        GameVariant.Vice | GameVariant.MyotismonPatch => "Vice with Myotismon patch",
        GameVariant.Vice | GameVariant.PanjyamonPatch => "Vice with Panjyamon patch",
        GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch => "Vice with Myotismon and Panjyamon patches",
        _ => "unknown mod"
    };

    public string DiscPath => _disc?.Path ?? string.Empty;

    /// <summary>Empty when there is something to show.</summary>
    public string Message
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>Show the screen of the player each time they enter another one. In between, the user can look at other screens.</summary>
    public bool SyncScreen
    {
        get => Config.SyncScreen;
        set
        {
            Config.SyncScreen = value;
            UserConfigurationManager.SaveConfiguration();

            UpdateSync();
        }
    }

    public bool CanShowCurrentScreen => ShowsLiveGame && !SyncScreen;

    public IReadOnlyList<string> Areas
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string? SelectedArea
    {
        get;
        set
        {
            if (value == field)
            {
                return;
            }

            SetField(ref field, value);

            GameDisc? disc = _disc;
            Places = disc == null ? [] : CreatePlaces(disc, value);
            Screens = Places.SelectMany(place => place.Versions).OrderBy(screen => PadNumbers(screen.Name), StringComparer.Ordinal).ToList();
            // The start of the area, which is not always the first name.
            SelectedScreen = Places.FirstOrDefault()?.Versions[0];
        }
    }

    /// <summary>The screens of the area, each of them once.</summary>
    public IReadOnlyList<PlaceOption> Places
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(AreaHasVersions));
        }
    } = [];

    /// <summary>Then there is always room for the buttons, so the pictures keep their size when another screen is selected.</summary>
    public bool AreaHasVersions => Places.Any(place => place.Versions.Count > 1);

    /// <summary>The lines between the places.</summary>
    public IReadOnlyList<PlaceConnection> PlaceConnections
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public PlaceOption? SelectedPlace
    {
        get => Places.FirstOrDefault(place => SelectedScreen != null && place.Versions.Contains(SelectedScreen));
        set
        {
            // A list without a selection must not close the screen.
            if (value != null && value != SelectedPlace)
            {
                SelectedScreen = value.Versions[0];
            }
        }
    }

    public string VersionsHeader => Versions.Count == 0 ? string.Empty : "Variants:";

    /// <summary>Empty when the selected screen has only one.</summary>
    public IReadOnlyList<ScreenOption> Versions => SelectedPlace is { Versions: { Count: > 1 } versions } ? versions : [];

    /// <summary>Null when the selected screen has only one version. The list also makes it null for a moment when it gets the versions of another screen.</summary>
    public ScreenOption? SelectedVersion
    {
        get;
        set
        {
            SetField(ref field, value);

            if (value != null)
            {
                SelectedScreen = value;
            }
        }
    }

    /// <summary>All versions of all screens of the area.</summary>
    public IReadOnlyList<ScreenOption> Screens
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public ScreenOption? SelectedScreen
    {
        get;
        set
        {
            if (value == field)
            {
                return;
            }

            SetField(ref field, value);
            OnPropertyChanged(nameof(SelectedPlace));
            OnPropertyChanged(nameof(VersionsHeader));
            OnPropertyChanged(nameof(Versions));
            SelectedVersion = Versions.Count == 0 ? null : value;

            ReadScreen();
        }
    }

    /// <summary>The parts of the day with other Digimon on the map. The lists have the whole day.</summary>
    public IReadOnlyList<PeriodOption> Periods
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public PeriodOption? SelectedPeriod
    {
        get;
        set
        {
            // The list makes it null for a moment when it gets other periods.
            if (value == null || value == field)
            {
                return;
            }

            SetField(ref field, value);

            Update();
        }
    }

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

    public string ResidentsHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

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

    public IReadOnlyList<ItemRow> Items
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string EnemiesHeader
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public IReadOnlyList<DigimonRow> Enemies
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public object? Map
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

    public IReadOnlyList<MapMarker> ItemMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>The places that several Digimon share, with their icons around them.</summary>
    public IReadOnlyList<SharedSpot> Spots
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>In the place where the game puts them when the player enters the screen, or where they are now.</summary>
    public IReadOnlyList<DigimonMarker> DigimonMarkers
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public IReadOnlyList<DigimonMovement> Movements
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public AndromonNarratorViewModelComponent Andromon { get; } = new();

    public MapLabelsViewModelComponent Labels { get; } = new();

    public MapPlayerViewModelComponent Player { get; } = new();

    // The connection can already be gone before the page knows it.
    private static bool ReadsLiveGame => LiveMemoryReader.Instance.Connected && Config.UsesDiscOfEmulator;

    private bool IsPlayerHere => ReadsLiveGame && _details?.Picture.Width > 0 && LiveMemoryReader.Instance.ItemSpawns.Screen == SelectedScreen?.Id;

    private bool IsLoaded => LiveMemoryReader.Instance.ScreenMap.Picture is { Width: > 0 } picture && picture.Screen == SelectedScreen?.Id;

    // While the game loads the screen of the player, the one of the disc is used, where nobody is yet.
    private ScreenPicture Live => IsLoaded ? LiveMemoryReader.Instance.ScreenMap.Picture : _details!.Picture;

    /// <summary>Reads what takes long on another thread, so a slow device keeps responding. After this, opening the same file is fast.</summary>
    protected async Task PrepareDisc(string path)
    {
        try
        {
            _prepared = await Task.Run(() =>
            {
                GameDisc disc = new(path);

                return (disc, disc.ReadConnections(disc.Screens));
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            // Opening it tells the user what is wrong.
            _prepared = null;
        }
    }

    /// <returns>Whether the file can be used.</returns>
    internal bool OpenDisc(string path)
    {
        try
        {
            _disc = _prepared?.Disc.Path == path ? _prepared.Value.Disc : new GameDisc(path);
            _connections = _prepared?.Disc.Path == path ? _prepared.Value.Connections : null;
            _prepared = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Fail("This file can't be opened, choose another ROM.", AndromonMapNarratorText.CANNOT_OPEN_TEXT);
        }
        catch (InvalidDataException ex)
        {
            return Fail($"{ex.Message.TrimEnd('.')}, choose a US version ROM.", $"{ex.Message}\n\n{AndromonMapNarratorText.WRONG_FILE_TEXT}");
        }

        // Another version of the game has the same screens.
        byte? screenId = SelectedScreen?.Id ?? (ReadsLiveGame ? LiveMemoryReader.Instance.ItemSpawns.Screen : null);
        HasDisc = true;
        Areas = _disc.Screens.Select(screen => screen.Area).Distinct().Order(StringComparer.Ordinal).ToList();
        DiscScreen screen = _disc.Screens.FirstOrDefault(screen => screen.Id == screenId) ?? _disc.Screens[0];
        SelectedArea = null;
        SelectScreen(screen);
        FollowPlayer();

        return true;

        bool Fail(string problem, string text)
        {
            DiscProblem = problem;

            // Another file that works stays open.
            if (_disc == null || _disc.Path == path)
            {
                CloseDisc();
                Andromon.Say(text);
            }

            return false;
        }
    }

    private void ShowCurrentScreen()
    {
        // Before a save is loaded, the player is not on a screen.
        if (ReadsLiveGame && _disc?.Screens.FirstOrDefault(screen => screen.Id == LiveMemoryReader.Instance.ItemSpawns.Screen) is { } screen && screen.Id != SelectedScreen?.Id)
        {
            SelectScreen(screen);
        }
    }

    private void FollowPlayer()
    {
        if (!SyncScreen || !ReadsLiveGame)
        {
            _followedScreen = null;
        } else if (IsShown && _disc != null && LiveMemoryReader.Instance.ItemSpawns.Screen != _followedScreen)
        {
            _followedScreen = LiveMemoryReader.Instance.ItemSpawns.Screen;
            ShowCurrentScreen();
        }
    }

    private void UpdateSync()
    {
        OnPropertyChanged(nameof(SyncScreen));
        OnPropertyChanged(nameof(CanShowCurrentScreen));

        FollowPlayer();
    }

    private void SelectScreen(DiscScreen screen)
    {
        SelectedArea = screen.Area;
        SelectedScreen = Screens.First(option => option.Id == screen.Id);
    }

    /// <returns>Null when the emulator has no file open that can be used. It can also have the whole game in its memory.</returns>
    private static string? FindDiscOfEmulator() => LiveMemoryReader.Instance.FindOpenFiles().FirstOrDefault(IsGameDisc);

    private static bool IsGameDisc(string path)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is not (".bin" or ".img" or ".iso"))
        {
            return false;
        }

        try
        {
            _ = new GameDisc(path);

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return false;
        }
    }

    /// <param name="path">Null when the user did not choose the emulator, or when it has no file open that can be used.</param>
    private void UseDiscOfEmulator(string? path)
    {
        if (path != null)
        {
            if (!HasDisc || path != Config.DiscPath)
            {
                UseDisc(path, true);
            }
        } else if (!HasDisc)
        {
            if (Config.UsesDiscOfEmulator)
            {
                Andromon.Say(AndromonMapNarratorText.NOT_FOUND_TEXT);
            } else
            {
                AskForDisc();
            }
        }
    }

    /// <summary>The next time it is also used without a connection.</summary>
    /// <param name="isOfEmulator">Otherwise the user chose the file, and it stays until they choose something else.</param>
    /// <returns>Whether the file can be used.</returns>
    internal bool UseDisc(string path, bool isOfEmulator = false)
    {
        // Opening it already reads the first screen, with or without the connection.
        bool usedDiscOfEmulator = Config.UsesDiscOfEmulator;
        Config.UsesDiscOfEmulator = isOfEmulator;

        if (!OpenDisc(path))
        {
            Config.UsesDiscOfEmulator = usedDiscOfEmulator;

            return false;
        }

        Config.DiscPath = path;
        UserConfigurationManager.SaveConfiguration();

        return true;
    }

    private void CloseDisc()
    {
        _disc = null;
        HasDisc = false;
        SelectedArea = null;
        Areas = [];
    }

    /// <summary>Lets the user choose between the emulator and a file again.</summary>
    internal void UnloadDisc()
    {
        CloseDisc();
        AskForDisc();

        Config.DiscPath = null;
        Config.UsesDiscOfEmulator = false;
        UserConfigurationManager.SaveConfiguration();
    }

    private void AskForDisc() => Andromon.Say(LiveMemoryReader.Instance.Connected ? AndromonMapNarratorText.NO_FILE_TEXT : AndromonMapNarratorText.NOT_CONNECTED_TEXT);

    protected abstract void ShowGameFile();

    /// <summary>Without a connection.</summary>
    protected abstract void SelectEmulator();

    private void UpdateConnection(bool isConnected)
    {
        bool isLost = IsConnected && !isConnected;
        IsConnected = isConnected;

        if (isLost && !HasDisc)
        {
            AskForDisc();
        }
    }

    private void UseEmulator()
    {
        if (LiveMemoryReader.Instance.Connected)
        {
            Config.UsesDiscOfEmulator = true;
            UseDiscOfEmulator(FindDiscOfEmulator());
        } else
        {
            SelectEmulator();
        }
    }

    // So "Screen 2" comes before "Screen 10".
    internal static string PadNumbers(string name) => Regex.Replace(name, "[0-9]+", number => number.Value.PadLeft(3, '0'));

    private List<PlaceOption> CreatePlaces(GameDisc disc, string? area)
    {
        ILookup<string, DiscScreen> places = disc.Screens.Where(screen => screen.IsIn(area)).ToLookup(screen => screen.Place);
        List<string> order = [];

        try
        {
            _connections ??= disc.ReadConnections(disc.Screens);
        }
        catch (IOException)
        {
            // Reading the screen itself tells it to the user.
        }

        Dictionary<byte, string> placeOfScreen = places.SelectMany(place => place).ToDictionary(screen => screen.Id, screen => screen.Place);
        IReadOnlyList<ScreenConnection> all = _connections ?? [];
        List<ScreenConnection> inArea = all.Where(connection => placeOfScreen.ContainsKey(connection.From) && placeOfScreen.ContainsKey(connection.To)).ToList();

        // The numbers follow the way the player walks, from the first screen that can be entered from another area. A building is not the start.
        HashSet<string> entrances = all.Where(connection => !placeOfScreen.ContainsKey(connection.From) && placeOfScreen.ContainsKey(connection.To))
            .Select(connection => placeOfScreen[connection.To])
            .ToHashSet();

        foreach (string first in places.Select(place => place.Key)
                     .OrderByDescending(place => places[place].First().AreaName.EndsWith("Entrance", StringComparison.Ordinal))
                     .ThenByDescending(place => places[place].First().AreaName == area)
                     .ThenByDescending(entrances.Contains)
                     .ThenBy(place => place, StringComparer.Ordinal))
        {
            AddWithNeighbors(first);
        }

        // The versions of a place have the same connections, and there are ways back.
        List<IGrouping<(int From, int To), (int From, int To, PicturePoint? Exit, PicturePoint? Entrance)>> ways = inArea
            .Select(connection => (From: order.IndexOf(placeOfScreen[connection.From]), To: order.IndexOf(placeOfScreen[connection.To]), connection.Exit, connection.Entrance))
            .Where(way => way.From != way.To)
            .Select(way => way.From < way.To ? way : (From: way.To, To: way.From, Exit: way.Entrance, Entrance: way.Exit))
            .GroupBy(way => (way.From, way.To))
            .ToList();
        List<(int From, int To, double X, double Y)> directions = ways
            .Select(way => (way.Key.From, way.Key.To, way.Average(door => (door.Exit?.X ?? 0) - (door.Entrance?.X ?? 0)), way.Average(door => (door.Exit?.Y ?? 0) - (door.Entrance?.Y ?? 0))))
            .ToList();

        IReadOnlyList<(int Column, int Row)> positions = AreaGrid.Find(area, order) ?? AreaLayout.Create(order.Count, directions);
        List<PlaceOption> options = order.Select((place, index) => new PlaceOption(GetName(place), places[place].ToList(), disc, positions[index])).ToList();
        PlaceConnections = ways
            .Select(way => (way.Key, Door: way.OrderByDescending(door => (door.Exit == null ? 0 : 1) + (door.Entrance == null ? 0 : 1)).First()))
            .Select(way => new PlaceConnection(way.Key.From, way.Key.To, way.Door.Exit, way.Door.Entrance))
            .ToList();

        return options;

        void AddWithNeighbors(string first)
        {
            Queue<string> queue = new([first]);

            while (queue.TryDequeue(out string? place))
            {
                if (order.Contains(place))
                {
                    continue;
                }

                order.Add(place);

                foreach (string neighbor in inArea.Where(connection => placeOfScreen[connection.From] == place)
                             .Select(connection => placeOfScreen[connection.To])
                             .Concat(inArea.Where(connection => placeOfScreen[connection.To] == place).Select(connection => placeOfScreen[connection.From]))
                             .Distinct()
                             .Order(StringComparer.Ordinal))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        // A name that more screens have gets a number.
        string GetName(string place)
        {
            string name = GetAreaName(place);
            List<string> sameName = order.Where(other => GetAreaName(other) == name).ToList();

            int number = sameName.IndexOf(place) + 1;
            // "Drill Tunnel Entrance" is just the entrance on the overview of the Drill Tunnel, and "Ancient Dino Region" the Dino Region of the Ancient Region.
            string prefix = area == "Ancient Region" ? "Ancient " : area + " ";
            string shortName = name != area && area != null && name.StartsWith(prefix, StringComparison.Ordinal) ? char.ToUpperInvariant(name[prefix.Length]) + name[(prefix.Length + 1)..] : name;

            return name switch
            {
                _ when name == area => $"Screen {number}",
                "Toy Mansion" => $"{name} Floor {number}",
                _ => sameName.Count > 1 ? $"{shortName} {number}" : shortName
            };
        }

        // The top of the lift is above the Top Area, but the game only calls it "Great Canyon".
        string GetAreaName(string place) => places[place].First().AreaName is var name && name == "Great Canyon" ? "Great Canyon Top Area" : name;
    }

    private void UpdateScreen()
    {
        if (IsShown)
        {
            FollowPlayer();
            ReadScreen();
        } else
        {
            _isOutdated = true;
        }
    }

    internal static ScreenDetails HideResidents(ScreenDetails details)
    {
        if (Config.ShowUnrecruitedResidents)
        {
            return details;
        }

        HashSet<string> hidden = details.Residents
            .Select(resident => resident.Name)
            .Where(name => details.Recruits.All(recruit => recruit.Name != name) && details.Digimon.Any(placed => placed.Name == name) && details.Digimon.All(placed => placed.Name != name || !placed.IsAvailable.Contains(true)))
            .ToHashSet();

        return details with
        {
            Residents = details.Residents.Where(resident => !hidden.Contains(resident.Name)).ToList(),
            Digimon = details.Digimon.Where(placed => !hidden.Contains(placed.Name)).ToList()
        };
    }

    private void ReadScreen()
    {
        _isOutdated = false;
        _details = null;

        if (_disc != null && SelectedScreen != null)
        {
            try
            {
                // The reader can still have the old progress when it has just lost the connection.
                _details = HideResidents(_disc.ReadScreen(SelectedScreen.Id, ReadsLiveGame ? LiveMemoryReader.Instance.GameProgress.Progress : null));
            }
            catch (IOException)
            {
                Andromon.Say(AndromonMapNarratorText.CANNOT_OPEN_TEXT);
            }
        }

        UpdatePicture(_details?.Picture ?? ScreenPicture.Empty);

        UpdatePeriods();
    }

    private void UpdatePeriods()
    {
        bool hadNow = Periods.Any(option => option.IsNow);
        List<PeriodOption> periods = CreatePeriods(_details?.Digimon ?? []);

        if (IsPlayerHere)
        {
            periods.Insert(0, PeriodOption.CreateNow());
        }

        if (periods.Select(option => option.Name).SequenceEqual(Periods.Select(option => option.Name)))
        {
            Update();
            return;
        }

        PeriodOption period = (hadNow ? null : periods.FirstOrDefault(option => option.IsNow))
                              ?? periods.FirstOrDefault(option => option.Name == SelectedPeriod?.Name)
                              ?? periods.First(option => option.Hours.Contains(NOON));
        Periods = periods;

        // This also updates the rest, because it is always a new object.
        SelectedPeriod = period;
    }

    private void UpdatePicture(ScreenPicture picture)
    {
        if (picture.Width == 0)
        {
            Map = null;
        } else if (Map == null || _mapPixelWidth != picture.Width || !picture.Pixels.AsSpan().SequenceEqual(_mapPixels))
        {
            Map = UiPlatform.CreatePicture(picture);
        }

        _mapPixels = picture.Pixels;
        _mapPixelWidth = picture.Width;
    }

    private static List<PeriodOption> CreatePeriods(IReadOnlyList<PlacedDigimon> digimon) => Enumerable.Range(0, 24)
        .GroupBy(hour => string.Join(' ', digimon.Select(placed => (placed.Chances[hour], placed.Chances[hour] > 0 && placed.IsAvailable[hour]))))
        .SelectMany(hours => HoursText.SplitPeriods(hours.ToList()))
        .OrderBy(hours => hours[0])
        .Select(hours => new PeriodOption(HoursText.Create(hours), hours))
        .ToList();

    /// <summary>The player came to this screen or left it, or something else on it changed than the places of the Digimon.</summary>
    private void UpdateNow()
    {
        if (!IsShown)
        {
            return;
        }

        // The player can already be on another screen, and then the old one must not be shown at another time first.
        FollowPlayer();

        if (IsPlayerHere != Periods.Any(option => option.IsNow))
        {
            UpdatePeriods();
        } else if (SelectedPeriod is { IsNow: true })
        {
            Update();
        }
    }

    // This happens many times per second, so the lists are only made again when they can be different.
    private void UpdateMovement()
    {
        bool isSame = IsPlayerHere && SelectedPeriod is { IsNow: true } && _namesOnScreen.SetEquals(Live.NamesOnScreen);

        if (IsShown && isSame)
        {
            ShowDigimonNow(CreateRows());
        } else
        {
            UpdateNow();
        }
    }

    private ScreenRows CreateRows() => new(_details?.Spawns ?? [], _details?.Recruits ?? [], _details?.Residents ?? [], _details?.Moves ?? [], _namesOnScreen, Config);

    private void Update()
    {
        bool isNow = IsPlayerHere && SelectedPeriod is { IsNow: true };
        // Every hour of the period is the same.
        List<(PlacedDigimon Placed, double Chance)> digimon = _details == null || SelectedPeriod == null || SelectedPeriod.IsNow
            ? []
            : _details.Digimon.Select(placed => (placed, placed.Chances[SelectedPeriod.Hours[0]])).Where(placed => placed.Item2 > 0).ToList();
        IReadOnlyList<ItemSpot> itemsHere = isNow ? LiveMemoryReader.Instance.ItemSpawns.ItemsOnScreen : [];
        _namesOnScreen = isNow
            ? Live.NamesOnScreen
            : digimon.Where(placed => !IsGone(placed.Placed, SelectedPeriod!.Hours[0])).Select(placed => placed.Placed.Name)
                .Concat((_details?.OtherRecruits ?? []).Select(recruit => recruit.Name).Where(name => !IsGoneRecruit(name)))
                .ToHashSet();
        Player.IsShown = isNow && IsLoaded && Config.ShowPlayer;
        ScreenRows rows = CreateRows();

        Recruits = ScreenRows.KeepIfSame(Recruits, rows.CreateRecruits());
        RecruitsHeader = Recruits.Count == 0 ? string.Empty : "Recruits";
        Residents = ScreenRows.KeepIfSame(Residents, rows.CreateResidents());
        ResidentsHeader = Residents.Count == 0 ? string.Empty : "Residents";
        List<ItemRow> items = _details == null || !Config.ShowItems ? [] : ScreenRows.CreateItems(itemsHere, _details.Items.Items, Config);
        Items = ScreenRows.KeepIfSame(Items, isNow ? items : items.Select(item => item with { IsHere = true }).ToList());
        ItemsHeader = Items.Count == 0 ? string.Empty : "Items";
        Enemies = ScreenRows.KeepIfSame(Enemies, rows.CreateEnemies());
        EnemiesHeader = Enemies.Count == 0 ? string.Empty : "Enemies";

        Message = _details is { Items.Items.Count: 0 } && rows.IsEmpty ? "No items or Digimon on this screen." : string.Empty;

        if (_details != null)
        {
            ExplainMap();
        }

        UpdateMap(digimon.Where(placed => rows.IsShownOnMap(placed.Placed.Name)).ToList(), itemsHere, isNow, rows);
    }

    private void ExplainMap()
    {
        if (Config.ShowRoutes)
        {
            Andromon.Say(AndromonMapNarratorText.ROUTES_TEXT);
        } else
        {
            Andromon.Hide();
        }
    }

    private void UpdateMap(IReadOnlyList<(PlacedDigimon Placed, double Chance)> digimon, IReadOnlyList<ItemSpot> itemsHere, bool isNow, ScreenRows rows)
    {
        if (_details is not { Picture: { Width: > 0 } picture })
        {
            ItemMarkers = [];
            Spots = [];
            DigimonMarkers = [];
            ShowMovements([]);
            Labels.SetItems([], false);
            Labels.Place([], 0, 0);
            return;
        }

        double scale = Math.Min(_maximumMapWidth / picture.Width, _maximumMapHeight / picture.Height);
        MapWidth = picture.Width * scale;
        MapHeight = picture.Height * scale;

        List<ItemSpot> freeSpots = _details.Items.Spots.Where(spot => !itemsHere.Any(item => item.TileX == spot.TileX && item.TileY == spot.TileY)).ToList();
        List<(ItemSpot Spot, bool LiesHere, MapPoint Position)> items = (Config.ShowItems ? itemsHere.Select(spot => (spot, true)).Concat(freeSpots.Select(spot => (spot, false))) : [])
            .Select(item => (item.Item1, item.Item2, KeepOnMap(ToMap(picture.GetTilePosition(item.Item1.TileX, item.Item1.TileY)), ScreenRows.ITEM_ICON_SIZE)))
            .ToList();
        ItemMarkers = ScreenRows.KeepIfSame(ItemMarkers, items.GroupBy(item => (item.Spot.TileX, item.Spot.TileY))
            .Select(group => new MapMarker(
                group.First().Spot.Item,
                string.Join(", ", group.Select(item => item.LiesHere ? item.Spot.Item.Name : AddChance(item.Spot.Item.Name, item.Spot.Chance))),
                group.First().Position.X,
                group.First().Position.Y,
                group.First().LiesHere,
                isNow && !group.First().LiesHere ? ScreenRows.NOT_HERE_OPACITY : 1))
            .ToList());
        Labels.SetItems(items.Select(item => (item.Spot.Item.Name, item.Position.X, item.Position.Y)), Config.ShowItemLabels);

        if (isNow)
        {
            ShowDigimonNow(rows);
            return;
        }

        // The script can have the same Digimon more than once in the same place. Only the one that says the most is shown.
        List<(string Name, DigimonPlace Place, double Chance, bool IsGone)> placed = digimon.Select(item => (item.Placed.Name, item.Placed.Place, item.Chance, IsGone: IsGone(item.Placed, SelectedPeriod!.Hours[0])))
            .Concat(_details.OtherRecruits.Where(recruit => rows.IsShownOnMap(recruit.Name)).Select(recruit => (recruit.Name, recruit.Place, Chance: 1d, IsGone: IsGoneRecruit(recruit.Name))))
            .GroupBy(item => (item.Name, item.Place.X, item.Place.Z))
            .Select(group => group.OrderBy(item => item.IsGone).ThenByDescending(item => item.Chance).ThenByDescending(item => item.Place.ChargeArea.Range).ThenByDescending(item => item.Place.CircleRange).First())
            .ToList();
        ShowMovements(placed.Where(item => !item.IsGone).Select(item => item.Place));
        (List<MapPoint> icons, List<SharedSpot> spots) = SharedSpots.Spread(placed.Select(item => (KeepOnMap(ToMap(picture.GetPosition(item.Place.X, item.Place.Z)), ScreenRows.DIGIMON_ICON_SIZE), item.IsGone)).ToList(), MapWidth, MapHeight);
        Spots = ScreenRows.KeepIfSame(Spots, spots);
        List<DigimonMarker> markers = placed.Select((item, index) => CreateMarker(item.Name, item.Place, icons[index], item.Chance, item.IsGone)).ToList();

        // New labels would start to flash all over again.
        if (!markers.Select(ToContent).SequenceEqual(DigimonMarkers.Select(ToContent)))
        {
            DigimonMarkers = markers;
        }

        Labels.Place(DigimonMarkers, MapWidth, MapHeight, Spots);

        static (string, double, bool, string?, double, double) ToContent(DigimonMarker marker) => (marker.Label.Text, marker.Label.Opacity, marker.Label.IsShown, marker.Label.Color, marker.Left, marker.Top);

        MapPoint KeepOnMap(MapPoint position, double iconSize) => new(ScreenRows.KeepOnMap(position.X, iconSize, MapWidth), ScreenRows.KeepOnMap(position.Y, iconSize, MapHeight));

        DigimonMarker CreateMarker(string digimonName, DigimonPlace place, MapPoint position, double chance, bool isGone)
        {
            MapLabel label = rows.CreateLabel(digimonName, place.ChargeArea.FollowsPlayer, chance, isGone);
            label.Color = GetColor(place);

            return new DigimonMarker(label, MapDigimonIcons.Find(digimonName))
            {
                Left = position.X,
                Top = position.Y,
                StandsStill = true
            };
        }

        static string AddChance(string name, double chance) => Config.ShowPercentages ? $"{name} ({ScreenRows.ToPercentage(chance)})" : name;
    }

    /// <summary>Whether it has joined the city already, or does not come yet at this hour.</summary>
    private bool IsGone(PlacedDigimon placed, int hour) => !placed.IsAvailable[hour] || IsGoneRecruit(placed.Name);

    private bool IsGoneRecruit(string name) => _details!.Recruits.Any(recruit => recruit.Name == name && (recruit.IsRecruited == true || !recruit.IsAvailable));

    /// <summary>Everyone in the place where they are now. Who should be there but is not, for example because it is defeated, is half transparent.</summary>
    private void ShowDigimonNow(ScreenRows rows)
    {
        (List<(MapDigimon Digimon, double Left, double Top)> digimon, List<SharedSpot> spots) = rows.FindOnMap(Live, Live.Digimon.Concat(FindMissing()), MapWidth, MapHeight);
        List<DigimonPlace?> places = digimon.Select(placed => placed.Digimon.IsGone ? null : FindPlace(placed.Digimon)).ToList();

        Spots = ScreenRows.KeepIfSame(Spots, spots);
        ShowMovements(places.OfType<DigimonPlace>());
        DigimonMarkers = rows.MoveMarkers(DigimonMarkers, digimon, places.Select(place => place == null ? null : GetColor(place)).ToList());
        Labels.Place(DigimonMarkers, MapWidth, MapHeight, Spots);
        Player.Move(Live, MapWidth, MapHeight, DigimonMarkers);

        // The game keeps the place where it put a Digimon. A scene can put one in a place that the disc does not have.
        DigimonPlace FindPlace(MapDigimon found) => _details!.Digimon.Select(placed => (placed.Name, placed.Place))
                                                        .Concat(_details.OtherRecruits)
                                                        .FirstOrDefault(placed => placed.Name == found.Name && placed.Place.X == found.ChargeArea.X && placed.Place.Z == found.ChargeArea.Z).Place
                                                    ?? new DigimonPlace(0, found.ChargeArea.X, found.ChargeArea.Z, [], 0, found.ChargeArea, []);
    }

    /// <returns>The Digimon that the script can put here, but that are not here now.</returns>
    private IEnumerable<MapDigimon> FindMissing()
    {
        return _details!.Digimon
            .Where(placed => placed.Chances[Math.Clamp(LiveMemoryReader.Instance.ScreenDigimon.Hour, 0, placed.Chances.Count - 1)] > 0)
            .Select(placed => (placed.Name, placed.Place))
            .Concat(_details.OtherRecruits)
            // Another one can be in the same place, and a scene can move one to a place that the disc does not have.
            .Where(placed => !Live.Digimon.Any(live => live.ChargeArea.X == placed.Place.X && live.ChargeArea.Z == placed.Place.Z)
                             && Live.Digimon.Count(live => live.Name == placed.Name) < _details.Digimon.Count(other => other.Name == placed.Name) + _details.OtherRecruits.Count(other => other.Name == placed.Name))
            .Select(placed => new MapDigimon(placed.Name, placed.Place.X, placed.Place.Z, placed.Place.ChargeArea, true));
    }

    private string? GetColor(DigimonPlace place) => _movingPlaces.IndexOf(place) is >= 0 and var index ? DigimonMovement.GetColor(index) : null;

    private void ShowMovements(IEnumerable<DigimonPlace> places)
    {
        List<DigimonPlace> moving = places.Where(place => Config.ShowRoutes && (place.Route.Count > 0 || CircleIsVisible(place) || place.ChargeArea.Range > 0)).ToList();

        // The lines and areas stay where they are while the Digimon move.
        if (moving.SequenceEqual(_movingPlaces))
        {
            return;
        }

        _movingPlaces = moving;
        Movements = moving.Select((place, index) => new DigimonMovement(
            CreateLine(place),
            place.ChargeArea.Corners.Select(corner => ToMap(corner.X, corner.Z)).ToList(),
            DigimonMovement.GetColor(index))).ToList();

        // On a screen with the camera far away, the icon of the Digimon covers its circle.
        bool CircleIsVisible(DigimonPlace place) => ToMap(place.X + place.CircleRange, place.Z).X - ToMap(place.X - place.CircleRange, place.Z).X > ScreenRows.DIGIMON_ICON_SIZE * 0.75;

        IReadOnlyList<MapPoint> CreateLine(DigimonPlace place)
        {
            if (place.CircleRange > 0)
            {
                return Enumerable.Range(0, CIRCLE_POINTS + 1)
                    .Select(point => Math.Tau * point / CIRCLE_POINTS)
                    .Select(angle => ToMap(place.X + (int)(place.CircleRange * Math.Cos(angle)), place.Z + (int)(place.CircleRange * Math.Sin(angle))))
                    .ToList();
            }

            if (place.Route.Count == 0)
            {
                return [];
            }

            // Two Digimon can walk the same route from another corner. The lines are only next to each other when they are made from the same points.
            List<DigimonPlace> sharers = moving.Where(other => other.Route.ToHashSet().SetEquals(place.Route)).ToList();
            List<(int X, int Z)> route = sharers[0].Route.ToList();

            return RouteLine.Create(
                ToMap(place.X, place.Z),
                route.Select(point => ToMap(point.X, point.Z)).ToList(),
                route.IndexOf(place.Route[0]),
                sharers.Count,
                sharers.IndexOf(place));
        }

        MapPoint ToMap(int x, int z) => this.ToMap(_details!.Picture.GetPosition(x, z));
    }

    private MapPoint ToMap((double X, double Y) pixel) => new(pixel.X * MapWidth / _details!.Picture.Width, pixel.Y * MapHeight / _details.Picture.Height);

    public void SpeakAgain() => Andromon.SpeakAgain();

    public void Dispose()
    {
        _disposables.Dispose();
        Andromon.Dispose();
    }
}