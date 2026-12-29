using System;

namespace DigimonWorld.Frontend.WPF.Windows.Main;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainWindowViewModel(this);

        DataContext = _viewModel;

        SlidingPage.PageShown += _ => _viewModel.ShowPanes();

        WindowTransparency.Apply(
            this,
            OuterBorderWindow,
            [_viewModel, _viewModel.LeftPaneViewModelComponent, _viewModel.RightPaneViewModelComponent, _viewModel.BottomPaneViewModelComponent],
            [nameof(MainWindowViewModel.ClockTime), nameof(MainWindowViewModel.ClockRotationAngle)]);

        Closed += MainWindow_Closed;
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _viewModel.Dispose();
    }
}