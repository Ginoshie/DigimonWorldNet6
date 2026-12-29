using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DigimonWorld.Frontend.WPF.Controls;

/// <summary>A combo box that is as wide as its widest item, also when another item is selected. With other items it keeps its width by <see cref="WidestText"/>. The padding is the space around the text, with the arrow.</summary>
public sealed class FittingComboBox : ComboBox
{
    // The left and right border of the box in DefaultComboboxStyle.
    private const double BORDER_WIDTH = 5;

    /// <summary>The widest text it can ever have.</summary>
    public string WidestText { get; set; } = string.Empty;

    protected override Size MeasureOverride(Size constraint)
    {
        Size size = base.MeasureOverride(constraint);
        double widestItem = Items.Cast<object>().Append(WidestText).Max(MeasureText);

        return new Size(Math.Min(constraint.Width, BORDER_WIDTH + Padding.Left + widestItem + Padding.Right), size.Height);
    }

    private double MeasureText(object item)
    {
        // The text in the box gets its font from the style of the app. This one is not on the screen, so it does not find that by itself.
        TextBlock text = new() { Style = TryFindResource(typeof(TextBlock)) as Style, Text = item.ToString(), FontSize = FontSize, UseLayoutRounding = UseLayoutRounding };
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        return text.DesiredSize.Width;
    }
}