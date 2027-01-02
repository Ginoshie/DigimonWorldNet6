using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Training;
using DigimonWorld.Frontend.Handheld.Inputs;

namespace DigimonWorld.Frontend.Handheld.Pages;

public sealed partial class TrainingView : UserControl
{
    public TrainingView()
    {
        InitializeComponent();
    }

    private TrainingViewModel ViewModel => (TrainingViewModel)DataContext!;

    private void OnKabuterimonClick(object? sender, RoutedEventArgs e) => ViewModel.KabuterimonIsRecruited = !ViewModel.KabuterimonIsRecruited;

    private void OnKuwagamonClick(object? sender, RoutedEventArgs e) => ViewModel.KuwagamonIsRecruited = !ViewModel.KuwagamonIsRecruited;

    private void OnManualClick(object? sender, RoutedEventArgs e) => ViewModel.HasTrainingManual = !ViewModel.HasTrainingManual;

    private void OnUpgradedClick(object? sender, RoutedEventArgs e)
    {
        TrainingRowViewModel row = (TrainingRowViewModel)((Button)sender!).DataContext!;
        row.IsUpgraded = !row.IsUpgraded;
    }

    private void OnTrainingsClick(object? sender, RoutedEventArgs e) => Show(TrainingsPart);

    private void OnUpgradesClick(object? sender, RoutedEventArgs e) => Show(UpgradesPart);

    private void OnMovesClick(object? sender, RoutedEventArgs e) => Show(MovesPart);

    private void Show(Control part)
    {
        TrainingsPart.IsVisible = part == TrainingsPart;
        UpgradesPart.IsVisible = part == UpgradesPart;
        MovesPart.IsVisible = part == MovesPart;
    }

    private void OnCurrentClick(object? sender, RoutedEventArgs e)
    {
        TrainingRowViewModel row = (TrainingRowViewModel)((Button)sender!).DataContext!;
        OpenNumberPad(row, TrainingText.GetCurrentTitle(row.Name), TrainingText.CURRENT_HINT, () => row.Current, value => row.Current = (int)value);
    }

    private void OnGoalClick(object? sender, RoutedEventArgs e)
    {
        TrainingRowViewModel row = (TrainingRowViewModel)((Button)sender!).DataContext!;
        OpenNumberPad(row, TrainingText.GetGoalTitle(row.Name), TrainingText.GOAL_HINT, () => row.Goal, value => row.Goal = (int)value);
    }

    private void OpenNumberPad(TrainingRowViewModel row, string label, string hint, Func<long> getter, Action<long> setter)
    {
        if (this.FindAncestorOfType<MainView>()?.DataContext is MainViewModel main)
        {
            main.NumberPad.Open(new NumberInput(label, hint, 0, row.Maximum, getter, setter));
        }
    }
}