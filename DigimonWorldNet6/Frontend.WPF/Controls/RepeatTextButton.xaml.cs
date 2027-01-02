using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DigimonWorld.Frontend.Common.Constants;

namespace DigimonWorld.Frontend.WPF.Controls;

/// <summary>Says the first text of a Digimon again. It lies on top of every text box, always at the same distance from its top right corner, so the margins of the text do not matter.</summary>
public sealed partial class RepeatTextButton : UserControl
{
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(RepeatTextButton));
    public static readonly DependencyProperty HintProperty = DependencyProperty.Register(nameof(Hint), typeof(string), typeof(RepeatTextButton), new PropertyMetadata(string.Empty, (sender, e) => ((RepeatTextButton)sender).Tip.Content = e.NewValue));

    public RepeatTextButton()
    {
        InitializeComponent();
        Tip.Content = UiText.REPEAT_INTRODUCTION;
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>The tooltip, when it has to say more than that the introduction is shown again.</summary>
    public string Hint
    {
        get => (string)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }
}