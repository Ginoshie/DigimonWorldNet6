using Avalonia;
using Avalonia.Controls;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>A value the user can only look at.</summary>
public sealed partial class StatRow : UserControl
{
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<StatRow, string?>(nameof(Label));

    public static readonly StyledProperty<object?> ValueProperty = AvaloniaProperty.Register<StatRow, object?>(nameof(Value));

    public StatRow() => InitializeComponent();

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }
}