namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.ItemSpawns;

public partial class ItemSpawnsUserControl
{
    public ItemSpawnsUserControl()
    {
        DataContext = new ItemSpawnsViewModel();
        InitializeComponent();
    }
}