using System.Globalization;
using System.Windows;
using System.Windows.Media;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>The name tag of an icon on the map.</summary>
/// <param name="key">The name in the list, which makes the label flash.</param>
/// <param name="text">What it says, with the chance when there is one.</param>
public sealed class MapLabel(string key, string text) : BaseViewModel
{
    // The same as in MapLabelTemplate.
    private const double FONT_SIZE = 12;
    private const double PADDING = 5;

    public string Key { get; } = key;

    public string Text { get; } = text;

    public double Width { get; } = MeasureText(text) + PADDING * 2;

    /// <summary>Lower for a Digimon that is defeated or recruited.</summary>
    public double Opacity { get; init; } = 1;

    public double IconSize { get; init; }

    /// <summary>The same as of the route and the area of the Digimon. Null when it has none.</summary>
    public Brush? Color
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>The middle of the icon.</summary>
    public double IconLeft { get; set; }

    public double IconTop { get; set; }

    /// <summary>From the middle of the icon to the top of the label. Null when it has no place yet.</summary>
    public double? Offset { get; set; }

    /// <summary>The choice in the settings. A label that flashes is always shown.</summary>
    public bool IsShown
    {
        get;
        set => SetField(ref field, value);
    }

    public bool IsHighlighted
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>The middle of the label. Not the same as of the icon at the edge of the map.</summary>
    public double Left
    {
        get;
        set => SetField(ref field, value);
    }

    public double Top
    {
        get;
        set => SetField(ref field, value);
    }

    private static double MeasureText(string text)
    {
        Typeface typeface = new((FontFamily)Application.Current.FindResource("Dw1Font"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, FONT_SIZE, Brushes.White, 1).Width;
    }
}