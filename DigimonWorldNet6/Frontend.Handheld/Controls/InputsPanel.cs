using System;
using Avalonia;
using Avalonia.Controls;
using DigimonWorld.Frontend.Handheld.Inputs;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Two inputs next to each other, or as many as the page chooses. Buttons, settings and a list without a label get a row of their own.</summary>
public sealed class InputsPanel : Panel
{
    public static readonly AttachedProperty<int> ColumnsProperty = AvaloniaProperty.RegisterAttached<InputsPanel, Control, int>("Columns", 2, inherits: true);

    public static int GetColumns(Control control) => control.GetValue(ColumnsProperty);

    public static void SetColumns(Control control, int value) => control.SetValue(ColumnsProperty, value);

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
        int columns = GetColumns(this);

        foreach (Control child in Children)
        {
            bool isWide = child.DataContext is ActionsInput or ChoiceInput or ListInput { ShowsLabel: false };
            double childWidth = isWide ? width : width / columns;

            if (column == columns || (isWide && column > 0))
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
            column += isWide ? columns : 1;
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