using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using DigimonWorld.Frontend.Common.DigiRadar;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>Puts the screens of an area where they are in the game.</summary>
public sealed class PlacesPanel : Panel
{
    /// <summary>With the frame. Smaller pictures are in the middle of it, so all pictures in a row are on the same height.</summary>
    public const double PICTURE_HEIGHT = 66;

    private const double CELL_WIDTH = 132;
    private const double CELL_HEIGHT = 108;
    private const double MARGIN = 4;

    /// <returns>The areas for the places, in the same order. The first column and row of an area can be empty, and are left out.</returns>
    public static List<Rect> GetCells(IReadOnlyList<PlaceOption> places) => places
        .Select(place => new Rect((place.Column - places.Min(other => other.Column)) * CELL_WIDTH, (place.Row - places.Min(other => other.Row)) * CELL_HEIGHT, CELL_WIDTH, CELL_HEIGHT))
        .ToList();

    /// <returns>The middle of the picture in a cell, where the lines start.</returns>
    public static Point GetMiddleOfPicture(Rect cell) => new(cell.Center.X, cell.Top + MARGIN + PICTURE_HEIGHT / 2);

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (Control child in Children)
        {
            child.Measure(new Size(CELL_WIDTH, CELL_HEIGHT));
        }

        Rect area = GetCells(GetPlaces()).Aggregate(default(Rect), (all, cell) => all.Union(cell));

        return area.Size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach ((Control child, Rect cell) in Children.Zip(GetCells(GetPlaces())))
        {
            child.Arrange(cell);
        }

        return finalSize;
    }

    private List<PlaceOption> GetPlaces() => Children.Select(child => (PlaceOption)child.DataContext!).ToList();
}