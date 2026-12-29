using System;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DigimonWorld.Frontend.WPF.Windows.Main;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainWindowViewModel(this);

        DataContext = _viewModel;

        SlidingPage.PageShown += page => _viewModel.ShowPanes((UserControl)page!);

        WindowTransparency.Apply(
            this,
            OuterBorderWindow,
            [_viewModel, _viewModel.LeftPaneViewModelComponent, _viewModel.RightPaneViewModelComponent, _viewModel.BottomPaneViewModelComponent, _viewModel.AreaOverviewPaneViewModelComponent],
            [nameof(MainWindowViewModel.ClockTime), nameof(MainWindowViewModel.ClockRotationAngle)]);

        ContentRendered += MainWindow_ContentRendered;
        Closed += MainWindow_Closed;
    }

    // The window is on the screen first, so this does not make the start slower.
    private void MainWindow_ContentRendered(object? sender, EventArgs e) => Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, _viewModel.PrepareDigiRadar);

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }
}