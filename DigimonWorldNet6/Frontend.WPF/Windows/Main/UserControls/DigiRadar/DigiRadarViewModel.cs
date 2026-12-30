using System.Windows;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig.Dialogs;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar.Dialogs;
using Shared.Services;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

public sealed class DigiRadarViewModel() : DigiRadarViewModelBase(550, 440)
{
    protected override void ShowGameFile()
    {
        GameFileDialog dialog = new()
        {
            Owner = Application.Current.MainWindow
        };
        dialog.DataContext = new GameFileViewModel(dialog, this);
        dialog.ShowDialog();
    }

    protected override void SelectEmulator()
    {
        EmulatorProcessPickerDialog dialog = new()
        {
            Owner = Application.Current.MainWindow
        };
        EmulatorProcessPickerViewModel viewModel = new(dialog);
        dialog.DataContext = viewModel;

        if (dialog.ShowDialog() == true && viewModel.SelectedProcess != null)
        {
            Config.UsesDiscOfEmulator = true;
            UserConfigurationManager.SetEmulatorProcessName(viewModel.SelectedProcess.Name);
            UserConfigurationManager.SaveConfiguration();
        }
    }
}