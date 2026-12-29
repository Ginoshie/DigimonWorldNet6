using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Media;

namespace DigimonWorld.Frontend.WPF.Windows.GeneralConfig.Utility;

/// <param name="attachCommand">Runs on a double click.</param>
public class ProcessItemViewModel(Process process, ICommand? attachCommand = null)
{
    public Process Process { get; } = process;
    public string Name => Process.ProcessName;
    public string Title => Process.MainWindowTitle;
    public ImageSource? Icon { get; } = ProcessIconHelper.GetIcon(process);
    public ICommand? AttachCommand { get; } = attachCommand;
}