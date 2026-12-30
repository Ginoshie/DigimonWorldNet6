using System;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>The map, the lists and the other screens of the area do not fit next to each other, so there is a button for each.</summary>
public sealed class DigiRadarPageViewModel : DigiRadarViewModelBase
{
    private const double MAP_WIDTH = 548;
    private const double MAP_HEIGHT = 330;

    public DigiRadarPageViewModel() : base(MAP_WIDTH, MAP_HEIGHT, false)
    {
        ShowMapCommand = new CommandHandler(() => Part = DigiRadarPart.Map);
        ShowListsCommand = new CommandHandler(() => Part = DigiRadarPart.Lists);
        ShowScreensCommand = new CommandHandler(() => Part = DigiRadarPart.Screens);
        SelectPlaceCommand = new RelayCommand<PlaceOption>(SelectPlace);

        if (Config.DiscPath is { } path)
        {
            Open(path);
        }
    }

    public ICommand ShowMapCommand { get; }

    public ICommand ShowListsCommand { get; }

    public ICommand ShowScreensCommand { get; }

    public ICommand SelectPlaceCommand { get; }

    public bool IsReading
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(AsksForFile));
        }
    }

    public bool AsksForFile => !HasDisc && !IsReading;

    public string FileProblem
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public bool MapIsShown => Part == DigiRadarPart.Map;

    /// <summary>Lets the user choose a file. It gives null when they do not choose one.</summary>
    public static Func<Task<string?>> ChooseFile { get; set; } = () => Task.FromResult<string?>(null);

    public bool ListsAreShown => Part == DigiRadarPart.Lists;

    public bool ScreensAreShown => Part == DigiRadarPart.Screens;

    private DigiRadarPart Part
    {
        get;
        set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(MapIsShown));
            OnPropertyChanged(nameof(ListsAreShown));
            OnPropertyChanged(nameof(ScreensAreShown));
        }
    }

    protected override async void ShowGameFile()
    {
        if (await ChooseFile() is { } path)
        {
            Open(path);
        }
    }

    private async void Open(string path)
    {
        IsReading = true;
        await PrepareDisc(path);

        // RetroArch does not tell which file it has open, so the user chooses the same one.
        FileProblem = UseDisc(path, true) ? string.Empty : DiscProblem;
        IsReading = false;
    }

    protected override void SelectEmulator() => ShowGameFile();

    private void SelectPlace(PlaceOption? place)
    {
        SelectedPlace = place;
        Part = DigiRadarPart.Map;
    }
}