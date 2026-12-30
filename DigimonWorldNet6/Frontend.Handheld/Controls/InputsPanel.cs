using System;
using Avalonia;
using Avalonia.Controls;
using DigimonWorld.Frontend.Handheld.Inputs;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Two inputs next to each other. Buttons and settings get a row of their own.</summary>
public sealed class InputsPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize) => new(availableSize.Width, Place(availableSize.Width, (child, area) => child.Measure(area.Size), measuresFirst: true));

    protected override Size ArrangeOverride(Size finalSize)
    {
        Place(finalSize.Width, (child, area) => child.Arrange(area), measuresFirst: false);

        return finalSize;
    }

    /// <returns>The height of all rows.</returns>
    private double Place(double width, Action<Control, Rect> place, bool measuresFirst)
    {
        double top = 0;
        double rowHeight = 0;
        int column = 0;

        foreach (Control child in Children)
        {
            bool isWide = child.DataContext is ActionsInput or ChoiceInput;
            double childWidth = isWide ? width : width / 2;

            if (column == 2 || (isWide && column > 0))
            {
                NextRow();
            }

            if (measuresFirst)
            {
                place(child, new Rect(0, 0, childWidth, double.PositiveInfinity));
            } else
            {
                place(child, new Rect(column * childWidth, top, childWidth, child.DesiredSize.Height));
            }

            rowHeight = Math.Max(rowHeight, child.DesiredSize.Height);
            column += isWide ? 2 : 1;
        }

        return top + rowHeight;

        void NextRow()
        {
            top += rowHeight;
            rowHeight = 0;
            column = 0;
        }
    }
}