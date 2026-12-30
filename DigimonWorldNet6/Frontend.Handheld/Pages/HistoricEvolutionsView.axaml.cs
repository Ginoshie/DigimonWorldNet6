using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.HistoricEvolutionPicker;
using DigimonWorld.Frontend.Common.Models;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed partial class HistoricEvolutionsView : UserControl
{
    private HistoricEvolutionPickerViewModel? _picker;

    public HistoricEvolutionsView()
    {
        InitializeComponent();
        LayoutUpdated += (_, _) => MarkSelected();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_picker != null)
        {
            _picker.PropertyChanged -= OnPickerChanged;
        }

        _picker = (DataContext as MainViewModel)?.HistoricEvolutions;

        if (_picker != null)
        {
            _picker.PropertyChanged += OnPickerChanged;
        }
    }

    private void OnPickerChanged(object? sender, PropertyChangedEventArgs e) => MarkSelected();

    private void OnIconClick(object? sender, RoutedEventArgs e)
    {
        _picker?.HistoricEvolutionClickedCommand.Execute(((Control)sender!).DataContext);
        MarkSelected();
    }

    private void MarkSelected()
    {
        foreach (Button button in this.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("historic")))
        {
            button.Classes.Set("selected", button.DataContext is DigimonIcon icon && _picker?.HistoricEvolutions.Contains(icon.DigimonName) == true);
        }
    }
}