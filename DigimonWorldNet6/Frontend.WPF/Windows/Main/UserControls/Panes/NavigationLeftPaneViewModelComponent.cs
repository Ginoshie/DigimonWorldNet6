using DigimonWorld.Frontend.Common.ViewModelComponents;
using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.TamerVision;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Training;
using ReactiveUI;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

public class NavigationLeftPaneViewModelComponent : PaneBaseViewModel, IDisposable
{
    private const double PANEL_OPENED_X_OFFSET = 12;
    private const double PANEL_CLOSED_X_OFFSET = 216;

    // From left to right and then from top to bottom in the menu.
    private const int EVOLUTION_CALCULATOR_POSITION = 0;
    private const int DIGI_WIKI_POSITION = 1;
    private const int TAMER_VISION_POSITION = 2;
    private const int EVO_TREE_HELPER_POSITION = 3;
    private const int DIGI_RADAR_POSITION = 4;
    private const int CHEAT_SHEET_POSITION = 5;
    private const int TRAINING_POSITION = 6;

    private readonly Action<UserControl> _setCurrentSelectedMainWindowContent;
    private readonly CompositeDisposable _disposable;

    private readonly Lazy<EvolutionCalculatorUserControl> _evolutionCalculatorUserControl = new();
    private readonly Lazy<DigiWikiUserControl> _digiWikiUserControl = new();
    private readonly Lazy<TamerVisionUserControl> _tamerVisionUserControl = new();
    private readonly Lazy<EvoTreeHelperUserControl> _evoTreeHelperUserControl = new();
    private readonly Lazy<DigiRadarUserControl> _digiRadarUserControl = new();
    private readonly Lazy<CheatSheetUserControl> _cheatSheetUserControl = new();
    private readonly Lazy<TrainingUserControl> _trainingUserControl = new();

    public NavigationLeftPaneViewModelComponent(Action<UserControl> setCurrentSelectedMainWindowContent)
    {

        _setCurrentSelectedMainWindowContent = setCurrentSelectedMainWindowContent;
        ToggleLeftPaneCommand = new CommandHandler(ToggleLeftPane);

        ShowEvolutionCalculatorCommand = new CommandHandler(ShowEvolutionCalculator);

        ShowDigiWikiCommand = new CommandHandler(ShowDigiWiki);

        ShowTamerVisionCommand = new CommandHandler(ShowTamerWiki);

        ShowEvoTreeHelperCommand = new CommandHandler(ShowEvoTreeHelper);
        
        ShowDigiRadarCommand = new CommandHandler(ShowDigiRadar);

        ShowCheatSheetCommand = new CommandHandler(ShowCheatSheet);

        ShowTrainingCommand = new CommandHandler(ShowTraining);

        (SelectedPosition, InitialContent) = UserConfigurationManager.GeneralConfig.StartPage switch
        {
            StartPage.DigiWiki => (DIGI_WIKI_POSITION, (UserControl)_digiWikiUserControl.Value),
            StartPage.TamerVision => (TAMER_VISION_POSITION, _tamerVisionUserControl.Value),
            StartPage.EvoTree => (EVO_TREE_HELPER_POSITION, _evoTreeHelperUserControl.Value),
            StartPage.DigiRadar => (DIGI_RADAR_POSITION, _digiRadarUserControl.Value),
            StartPage.CheatSheet => (CHEAT_SHEET_POSITION, _cheatSheetUserControl.Value),
            StartPage.Training => (TRAINING_POSITION, _trainingUserControl.Value),
            _ => (EVOLUTION_CALCULATOR_POSITION, _evolutionCalculatorUserControl.Value)
        };

        PaneOffset = PaneIsOpen ? PANEL_OPENED_X_OFFSET : PANEL_CLOSED_X_OFFSET;

        _disposable = new CompositeDisposable(
            this.WhenAnyValue(x => x.PaneIsOpen)
                .Select(paneIsOpen => paneIsOpen ? PANEL_OPENED_X_OFFSET : PANEL_CLOSED_X_OFFSET)
                .DistinctUntilChanged()
                .Select(targetOffset => AnimateOffset(PaneOffset, targetOffset))
                .Switch()
                .Subscribe(v => PaneOffset = v));
    }

    public ICommand ToggleLeftPaneCommand { get; }

    public ICommand ShowEvolutionCalculatorCommand { get; }

    public ICommand ShowDigiWikiCommand { get; }

    public ICommand ShowTamerVisionCommand { get; }

    public ICommand ShowEvoTreeHelperCommand { get; }

    public ICommand ShowDigiRadarCommand { get; }

    public ICommand ShowCheatSheetCommand { get; }

    public ICommand ShowTrainingCommand { get; }

    /// <summary>The start page that the user chose in the settings.</summary>
    public UserControl InitialContent { get; }

    /// <summary>The place of the button of the current page in the menu. The pages slide in that direction.</summary>
    public int SelectedPosition
    {
        get;
        private set
        {
            SetField(ref field, value);

            OnPropertyChanged(nameof(EvolutionCalculatorIsSelected));
            OnPropertyChanged(nameof(DigiWikiIsSelected));
            OnPropertyChanged(nameof(TamerVisionIsSelected));
            OnPropertyChanged(nameof(EvoTreeHelperIsSelected));
            OnPropertyChanged(nameof(DigiRadarIsSelected));
            OnPropertyChanged(nameof(CheatSheetIsSelected));
            OnPropertyChanged(nameof(TrainingIsSelected));
        }
    }

    public bool EvolutionCalculatorIsSelected => SelectedPosition == EVOLUTION_CALCULATOR_POSITION;
    public bool DigiWikiIsSelected => SelectedPosition == DIGI_WIKI_POSITION;
    public bool TamerVisionIsSelected => SelectedPosition == TAMER_VISION_POSITION;
    public bool EvoTreeHelperIsSelected => SelectedPosition == EVO_TREE_HELPER_POSITION;
    public bool DigiRadarIsSelected => SelectedPosition == DIGI_RADAR_POSITION;
    public bool CheatSheetIsSelected => SelectedPosition == CHEAT_SHEET_POSITION;
    public bool TrainingIsSelected => SelectedPosition == TRAINING_POSITION;

    /// <summary>These pages show which evolution the Digimon gets, and that depends on the ones the player had before.</summary>
    public bool UsesHistoricEvolutions => EvolutionCalculatorIsSelected || TamerVisionIsSelected || EvoTreeHelperIsSelected;

    /// <summary>Makes the page of the Digi-Radar before the user opens it, because the first time takes long: it reads the game file and has the most controls.</summary>
    public DigiRadarUserControl PrepareDigiRadar()
    {
        DigiRadarUserControl page = _digiRadarUserControl.Value;
        page.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        page.Arrange(new Rect(page.DesiredSize));

        return page;
    }

    private void ShowEvolutionCalculator() => Show(EVOLUTION_CALCULATOR_POSITION, _evolutionCalculatorUserControl.Value);

    private void ShowDigiWiki() => Show(DIGI_WIKI_POSITION, _digiWikiUserControl.Value);

    private void ShowTamerWiki() => Show(TAMER_VISION_POSITION, _tamerVisionUserControl.Value);

    private void ShowEvoTreeHelper() => Show(EVO_TREE_HELPER_POSITION, _evoTreeHelperUserControl.Value);

    private void ShowDigiRadar() => Show(DIGI_RADAR_POSITION, _digiRadarUserControl.Value);

    private void ShowCheatSheet() => Show(CHEAT_SHEET_POSITION, _cheatSheetUserControl.Value);

    private void ShowTraining() => Show(TRAINING_POSITION, _trainingUserControl.Value);

    private void Show(int position, UserControl page)
    {
        if (position != SelectedPosition)
        {
            (page.DataContext as INarratedPage)?.SpeakAgain();
        }

        SelectedPosition = position;
        _setCurrentSelectedMainWindowContent(page);
    }

    public bool PaneIsOpen
    {
        get;
        private set => SetField(ref field, value);
    }

    public double PaneOffset
    {
        get;
        private set => SetField(ref field, value);
    }

    private void ToggleLeftPane() => PaneIsOpen = !PaneIsOpen;

    public void Dispose() => _disposable.Dispose();
}