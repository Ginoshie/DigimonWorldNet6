using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DigimonWorld.Frontend.Common.DigiRadar;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>The lines between the connected screens of a <see cref="PlacesPanel"/>, which lies on top of them. The lines of the selected screen have the color of its frame.</summary>
public sealed class PlaceLines : Control
{
    private static readonly Pen _line = new(Brush.Parse("#6789A5"), 3);
    private static readonly Pen _selectedLine = new(Brushes.Yellow, 3);

    public static readonly StyledProperty<IReadOnlyList<PlaceOption>> PlacesProperty = AvaloniaProperty.Register<PlaceLines, IReadOnlyList<PlaceOption>>(nameof(Places), []);

    public static readonly StyledProperty<IReadOnlyList<PlaceConnection>> ConnectionsProperty = AvaloniaProperty.Register<PlaceLines, IReadOnlyList<PlaceConnection>>(nameof(Connections), []);

    public static readonly StyledProperty<PlaceOption?> SelectedProperty = AvaloniaProperty.Register<PlaceLines, PlaceOption?>(nameof(Selected));

    static PlaceLines() => AffectsRender<PlaceLines>(PlacesProperty, ConnectionsProperty, SelectedProperty);

    public IReadOnlyList<PlaceOption> Places
    {
        get => GetValue(PlacesProperty);
        set => SetValue(PlacesProperty, value);
    }

    public IReadOnlyList<PlaceConnection> Connections
    {
        get => GetValue(ConnectionsProperty);
        set => SetValue(ConnectionsProperty, value);
    }

    public PlaceOption? Selected
    {
        get => GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        List<Rect> cells = PlacesPanel.GetCells(Places);

        // The places can already be of another area than the connections. The yellow lines last, so they are on top.
        foreach (PlaceConnection connection in Connections.Where(connection => Math.Max(connection.From, connection.To) < cells.Count).OrderBy(IsSelected))
        {
            Pen line = IsSelected(connection) ? _selectedLine : _line;
            Point from = PlacesPanel.GetMiddleOfPicture(cells[connection.From]);
            Point to = PlacesPanel.GetMiddleOfPicture(cells[connection.To]);

            // Around the corner, so a line is never diagonal.
            Point corner = new(to.X, from.Y);
            context.DrawLine(line, from, corner);
            context.DrawLine(line, corner, to);
        }

        bool IsSelected(PlaceConnection connection) => Places[connection.From] == Selected || Places[connection.To] == Selected;
    }
}