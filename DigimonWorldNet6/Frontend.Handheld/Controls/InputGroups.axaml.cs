using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Handheld.Inputs;
using DigimonWorld.Frontend.Handheld.Pages;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Shows groups of inputs, each kind of input in its own way.</summary>
public sealed partial class InputGroups : UserControl
{
    public static readonly StyledProperty<IReadOnlyList<InputGroup>> GroupsProperty = AvaloniaProperty.Register<InputGroups, IReadOnlyList<InputGroup>>(nameof(Groups), []);

    public InputGroups() => InitializeComponent();

    public IReadOnlyList<InputGroup> Groups
    {
        get => GetValue(GroupsProperty);
        set => SetValue(GroupsProperty, value);
    }

    private void OnNumberClick(object? sender, RoutedEventArgs e)
    {
        if (this.FindAncestorOfType<MainView>()?.DataContext is MainViewModel main)
        {
            main.NumberPad.Open(GetInput<NumberInput>(sender));
        }
    }

    private void OnLockClick(object? sender, RoutedEventArgs e)
    {
        NumberInput input = GetInput<NumberInput>(sender);
        input.IsLocked = !input.IsLocked;
    }

    private void OnFlagClick(object? sender, RoutedEventArgs e)
    {
        MemoryValueViewModel flag = GetInput<MemoryValueViewModel>(sender);
        flag.Value = !flag.Value;
    }

    private static T GetInput<T>(object? sender) => (T)((Control)sender!).DataContext!;
}