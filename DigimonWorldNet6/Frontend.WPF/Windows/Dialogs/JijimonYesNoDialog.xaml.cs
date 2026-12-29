namespace DigimonWorld.Frontend.WPF.Windows.Dialogs;

public partial class JijimonYesNoDialog
{
    public JijimonYesNoDialog(string message)
    {
        InitializeComponent();
        JijimonYesNoDialogViewModel viewModel = new(message, this);
        DataContext = viewModel;
        Closed += (_, _) => viewModel.Dispose();
    }

    public bool Result { get; set; }
}