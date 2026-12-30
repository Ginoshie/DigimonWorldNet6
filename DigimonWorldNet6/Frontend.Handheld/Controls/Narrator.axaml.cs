using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DigimonWorld.Frontend.Common.Services;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>A Digimon with its text box, like in the desktop app and on the website.</summary>
public sealed partial class Narrator : UserControl
{
    public static readonly StyledProperty<string> DigimonProperty = AvaloniaProperty.Register<Narrator, string>(nameof(Digimon), string.Empty);
    public static readonly StyledProperty<string> PictureProperty = AvaloniaProperty.Register<Narrator, string>(nameof(Picture), string.Empty);
    public static readonly StyledProperty<bool> IsFlippedProperty = AvaloniaProperty.Register<Narrator, bool>(nameof(IsFlipped));
    public static readonly StyledProperty<double> PortraitWidthProperty = AvaloniaProperty.Register<Narrator, double>(nameof(PortraitWidth), 68);
    public static readonly StyledProperty<string> TextProperty = AvaloniaProperty.Register<Narrator, string>(nameof(Text), string.Empty);
    public static readonly StyledProperty<string?> SpeechProperty = AvaloniaProperty.Register<Narrator, string?>(nameof(Speech));
    public static readonly StyledProperty<ICommand?> TapCommandProperty = AvaloniaProperty.Register<Narrator, ICommand?>(nameof(TapCommand));

    private SpeakingSimulator? _speakingSimulator;

    public Narrator() => InitializeComponent();

    public string Digimon
    {
        get => GetValue(DigimonProperty);
        set => SetValue(DigimonProperty, value);
    }

    public string Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    /// <summary>Looks the other way.</summary>
    public bool IsFlipped
    {
        get => GetValue(IsFlippedProperty);
        set => SetValue(IsFlippedProperty, value);
    }

    public double PortraitWidth
    {
        get => GetValue(PortraitWidthProperty);
        set => SetValue(PortraitWidthProperty, value);
    }

    /// <summary>What is in the text box right now.</summary>
    public string Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>What the Digimon says, word by word if the user has chosen that. Leave it out when a view model already does this for the text.</summary>
    public string? Speech
    {
        get => GetValue(SpeechProperty);
        set => SetValue(SpeechProperty, value);
    }

    /// <summary>Shows the whole text at once, for a text that comes from a view model.</summary>
    public ICommand? TapCommand
    {
        get => GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _speakingSimulator = new SpeakingSimulator();
        Speak();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _speakingSimulator?.Dispose();
        _speakingSimulator = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SpeechProperty)
        {
            Speak();
        } else if (change.Property == TextProperty)
        {
            ShowParagraphs();
        } else if (change.Property == IsFlippedProperty)
        {
            Portrait.RenderTransform = IsFlipped ? new ScaleTransform(-1, 1) : null;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        _speakingSimulator?.RequestInstantDisplay();
        TapCommand?.Execute(null);
    }

    /// <summary>The space between two paragraphs is lower than an empty line, so more text fits.</summary>
    private void ShowParagraphs()
    {
        Paragraphs.Children.Clear();
        TextBlock? paragraph = null;

        foreach (string line in Text.Split('\n').Select(line => line.Trim()))
        {
            if (line.Length == 0)
            {
                paragraph = null;
            } else if (paragraph != null)
            {
                paragraph.Text += '\n' + line;
            } else
            {
                paragraph = new TextBlock { Classes = { "wrap" }, Text = line };
                Paragraphs.Children.Add(paragraph);
            }
        }
    }

    private void Speak()
    {
        if (Speech is { } speech && _speakingSimulator != null)
        {
            _ = _speakingSimulator.SpeakAsync(speech, text => Text = text);
        }
    }
}