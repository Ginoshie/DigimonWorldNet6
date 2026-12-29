using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace DigimonWorld.Frontend.WPF.Controls;

/// <summary>Puts its children in columns of the same width. When something does not fit in its column, a column with room to spare gets smaller.</summary>
public sealed class FittingColumnsPanel : Panel
{
    private const double GAP = 4;

    private double[] _columnWidths = [];

    public int Columns { get; set; } = 1;

    protected override Size MeasureOverride(Size availableSize)
    {
        _columnWidths = new double[Columns];

        foreach ((int index, UIElement child) in InternalChildren.Cast<UIElement>().Index())
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _columnWidths[index % Columns] = Math.Max(_columnWidths[index % Columns], child.DesiredSize.Width + (index % Columns == Columns - 1 ? 0 : GAP));
        }

        return new Size(Math.Min(_columnWidths.Sum(), availableSize.Width), GetRowHeights().Sum());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double[] widths = Fit(finalSize.Width);
        List<double> rowHeights = GetRowHeights();

        foreach ((int index, UIElement child) in InternalChildren.Cast<UIElement>().Index())
        {
            int column = index % Columns;
            int row = index / Columns;
            child.Arrange(new Rect(widths.Take(column).Sum(), rowHeights.Take(row).Sum(), widths[column], rowHeights[row]));
        }

        return finalSize;
    }

    private double[] Fit(double width)
    {
        double equal = width / Columns;
        double missing = _columnWidths.Sum(column => Math.Max(0, column - equal));
        double spare = _columnWidths.Sum(column => Math.Max(0, equal - column));
        double part = spare == 0 ? 0 : Math.Min(1, missing / spare);

        return _columnWidths.Select(column => column > equal ? column : equal - (equal - column) * part).ToArray();
    }

    private List<double> GetRowHeights() => InternalChildren.Cast<UIElement>().Chunk(Columns).Select(row => row.Max(child => child.DesiredSize.Height)).ToList();
}