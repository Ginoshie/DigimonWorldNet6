using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Input;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiWiki;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvolutionCalculator;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.TamerVision;
using ReactiveUI;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

public class NavigationLeftPaneViewModelComponent : PaneBaseViewModel, IDisposable
{
    private const double PANEL_OPENED_X_OFFSET = 12;
    private const double PANEL_CLOSED_X_OFFSET = 120;

    private readonly Action<UserControl> _setCurrentSelectedMainWindowContent;
    private readonly CompositeDisposable _disposable;

    private readonly Lazy<EvolutionCalculatorUserControl> _evolutionCalculatorUserControl = new();
    private readonly Lazy<DigiWikiUserControl> _digiWikiUserControl = new();
    private readonly Lazy<TamerVisionUserControl> _tamerVisionUserControl = new();
    private readonly Lazy<EvoTreeHelperUserControl> _evoTreeHelperUserControl = new();
    private readonly Lazy<DigiRadarUserControl> _digiRadarUserControl = new();
    private readonly Lazy<CheatSheetUserControl> _cheatSheetUserControl = new();

    public NavigationLeftPaneViewModelComponent(Action<UserControl> setCurrentSelectedMainWindowContent)
    {
        SynchronizationContext uiSynchronizationContext = SynchronizationContext.Current!;

        _setCurrentSelectedMainWindowContent = setCurrentSelectedMainWindowContent;
        ToggleLeftPaneCommand = new CommandHandler(ToggleLeftPane);

        ShowEvolutionCalculatorCommand = new CommandHandler(ShowEvolutionCalculator);

        ShowDigiWikiCommand = new CommandHandler(ShowDigiWiki);

        ShowTamerVisionCommand = new CommandHandler(ShowTamerWiki);

        ShowEvoTreeHelperCommand = new CommandHandler(ShowEvoTreeHelper);
        
        ShowDigiRadarCommand = new CommandHandler(ShowDigiRadar);

        ShowCheatSheetCommand = new CommandHandler(ShowCheatSheet);

        PaneOffset = PaneIsOpen ? PANEL_OPENED_X_OFFSET : PANEL_CLOSED_X_OFFSET;

        _disposable = new CompositeDisposable(
            this.WhenAnyValue(x => x.PaneIsOpen)
                .Select(paneIsOpen => paneIsOpen ? PANEL_OPENED_X_OFFSET : PANEL_CLOSED_X_OFFSET)
                .DistinctUntilChanged()
                .Select(targetOffset => AnimateOffset(PaneOffset, targetOffset).ObserveOn(uiSynchronizationContext))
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

    public UserControl InitialContent => _evolutionCalculatorUserControl.Value;

    /// <summary>The place of the button of the current page, from top to bottom. The pages slide in that direction.</summary>
    public int SelectedPosition
    {
        get;
        private set => SetField(ref field, value);
    }

    private void ShowEvolutionCalculator() => Show(0, _evolutionCalculatorUserControl.Value);

    private void ShowDigiWiki() => Show(1, _digiWikiUserControl.Value);

    private void ShowTamerWiki() => Show(2, _tamerVisionUserControl.Value);

    private void ShowEvoTreeHelper() => Show(3, _evoTreeHelperUserControl.Value);

    private void ShowDigiRadar() => Show(4, _digiRadarUserControl.Value);

    private void ShowCheatSheet() => Show(5, _cheatSheetUserControl.Value);

    private void Show(int position, UserControl page)
    {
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