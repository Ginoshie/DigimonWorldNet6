using System;
using System.Reactive.Disposables.Fluent;
using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using ReactiveUI;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>The pictures of all screens of the area on the Digi-Radar, so the user sees which one to choose.</summary>
public sealed class AreaOverviewBottomPaneViewModelComponent : BottomPaneBaseViewModel
{
    // As high as the monitor has room for below the page, so the pictures are as large as possible.
    private const double MINIMUM_HEIGHT = 475;
    private const double MAXIMUM_HEIGHT = 660;
    private const double HEIGHT_OF_REST_OF_WINDOW = 720;
    // The longest word in a name fits below a picture.
    private const double MINIMUM_WIDTH = 780;

    private static readonly double _paneHeight = Math.Clamp(SystemParameters.WorkArea.Height - HEIGHT_OF_REST_OF_WINDOW, MINIMUM_HEIGHT, MAXIMUM_HEIGHT);

    public AreaOverviewBottomPaneViewModelComponent() : base(false, _paneHeight, true)
    {
        this.WhenAnyValue(x => x.DigiRadarIsShown, x => x.DigiRadar!.HasDisc, (isShown, hasDisc) => isShown && hasDisc)
            .Subscribe(isEnabled => PaneEnabled = isEnabled)
            .DisposeWith(Disposables);
    }

    public double PaneHeight => _paneHeight;

    /// <summary>Five normal pictures fit next to each other at this height, which is the most an area has. Only very wide pictures get smaller.</summary>
    public double PaneWidth => Math.Max(_paneHeight * 1.35 - 41, MINIMUM_WIDTH);

    /// <summary>Takes the space of the closed pane out of the window.</summary>
    public Thickness ClosedMargin => new(0, 0, 0, -_paneHeight);

    /// <summary>Null until the user opens the Digi-Radar.</summary>
    public DigiRadarViewModel? DigiRadar
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool DigiRadarIsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>Before the user opens the Digi-Radar.</summary>
    public void Prepare(DigiRadarUserControl page)
    {
        DigiRadar = (DigiRadarViewModel)page.DataContext;
        DigiRadar.IsShown = DigiRadarIsShown;
    }

    public void ShowPage(UserControl page)
    {
        DigiRadarIsShown = page is DigiRadarUserControl;

        if (DigiRadarIsShown)
        {
            DigiRadar = (DigiRadarViewModel)page.DataContext;
        }

        if (DigiRadar != null)
        {
            DigiRadar.IsShown = DigiRadarIsShown;
        }
    }
}