namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiMap;

public partial class DigiMapUserControl
{
    public DigiMapUserControl()
    {
        DataContext = new DigiMapViewModel();
        InitializeComponent();
    }
}