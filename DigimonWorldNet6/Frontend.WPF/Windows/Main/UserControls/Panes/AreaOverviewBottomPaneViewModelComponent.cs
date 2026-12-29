using System;
using System.Reactive.Disposables.Fluent;
using System.Windows;
using System.Windows.Controls;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiMap;
using ReactiveUI;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>The pictures of all screens of the area on the Digi-Map, so the user sees which one to choose.</summary>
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
        this.WhenAnyValue(x => x.DigiMapIsShown, x => x.DigiMap!.HasDisc, (isShown, hasDisc) => isShown && hasDisc)
            .Subscribe(isEnabled => PaneEnabled = isEnabled)
            .DisposeWith(Disposables);
    }

    public double PaneHeight => _paneHeight;

    /// <summary>Five normal pictures fit next to each other at this height, which is the most an area has. Only very wide pictures get smaller.</summary>
    public double PaneWidth => Math.Max(_paneHeight * 1.35 - 41, MINIMUM_WIDTH);

    /// <summary>Takes the space of the closed pane out of the window.</summary>
    public Thickness ClosedMargin => new(0, 0, 0, -_paneHeight);

    /// <summary>Null until the user opens the Digi-Map.</summary>
    public DigiMapViewModel? DigiMap
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool DigiMapIsShown
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>Before the user opens the Digi-Map.</summary>
    public void Prepare(DigiMapUserControl page)
    {
        DigiMap = (DigiMapViewModel)page.DataContext;
        DigiMap.IsShown = DigiMapIsShown;
    }

    public void ShowPage(UserControl page)
    {
        DigiMapIsShown = page is DigiMapUserControl;

        if (DigiMapIsShown)
        {
            DigiMap = (DigiMapViewModel)page.DataContext;
        }

        if (DigiMap != null)
        {
            DigiMap.IsShown = DigiMapIsShown;
        }
    }
}