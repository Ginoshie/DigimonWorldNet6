using DigimonWorld.Frontend.Common.Training;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Training;

public partial class TrainingUserControl
{
    public TrainingUserControl()
    {
        InitializeComponent();

        DataContext = new TrainingViewModel();
    }
}