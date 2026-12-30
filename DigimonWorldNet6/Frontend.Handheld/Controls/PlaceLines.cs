using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DigimonWorld.Frontend.Common.DigiRadar;

namespace DigimonWorld.Frontend.Handheld.Controls;

/// <summary>The lines between the connected screens of a <see cref="PlacesPanel"/>, which lies on top of them.</summary>
public sealed class PlaceLines : Control
{
    private static readonly Pen _line = new(Brush.Parse("#5F8CA3"), 3);

    public static readonly StyledProperty<IReadOnlyList<PlaceOption>> PlacesProperty = AvaloniaProperty.Register<PlaceLines, IReadOnlyList<PlaceOption>>(nameof(Places), []);

    public static readonly StyledProperty<IReadOnlyList<PlaceConnection>> ConnectionsProperty = AvaloniaProperty.Register<PlaceLines, IReadOnlyList<PlaceConnection>>(nameof(Connections), []);

    static PlaceLines() => AffectsRender<PlaceLines>(PlacesProperty, ConnectionsProperty);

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

    public override void Render(DrawingContext context)
    {
        List<Rect> cells = PlacesPanel.GetCells(Places);

        // The places can already be of another area than the connections.
        foreach (PlaceConnection connection in Connections.Where(connection => Math.Max(connection.From, connection.To) < cells.Count))
        {
            Point from = cells[connection.From].Center;
            Point to = cells[connection.To].Center;

            // Around the corner, so a line is never diagonal.
            Point corner = new(to.X, from.Y);
            context.DrawLine(_line, from, corner);
            context.DrawLine(_line, corner, to);
        }
    }
}