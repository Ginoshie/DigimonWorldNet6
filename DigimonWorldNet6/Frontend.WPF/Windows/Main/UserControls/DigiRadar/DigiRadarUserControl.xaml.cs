namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

public partial class DigiRadarUserControl
{
    public DigiRadarUserControl()
    {
        DataContext = new DigiRadarViewModel();
        InitializeComponent();
    }
}