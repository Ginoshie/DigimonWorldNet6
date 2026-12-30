using DigimonWorld.Frontend.Common.CheatSheet;
using System;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet;

public partial class CheatSheetUserControl : IDisposable
{
    private readonly CheatSheetViewModel _viewModel;

    public CheatSheetUserControl()
    {
        InitializeComponent();

        _viewModel = new CheatSheetViewModel();
        DataContext = _viewModel;
    }

    public void Dispose() => _viewModel.Dispose();
}