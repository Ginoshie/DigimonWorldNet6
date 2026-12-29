namespace DigimonWorld.Frontend.WPF.Windows.Dialogs;

public partial class NanimonErrorDialog
{
    public NanimonErrorDialog(string narratorName, string message, string? linkUrl = null)
    {
        InitializeComponent();
        NanimonErrorDialogViewModel viewModel = new(narratorName, message, linkUrl);
        DataContext = viewModel;
        Closed += (_, _) => viewModel.Dispose();
    }
}