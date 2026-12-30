using DigimonWorld.Frontend.Common.DigiRadar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>Puts the screens of an area where they are in the game, as large as fits, with lines between the ones that are connected. The lines of the selected screen and of the one below the mouse have the color of their frame.</summary>
public sealed class AreaOverviewPanel : Panel
{
    public static readonly DependencyProperty ConnectionsProperty = DependencyProperty.Register(
        nameof(Connections), typeof(IReadOnlyList<PlaceConnection>), typeof(AreaOverviewPanel), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsArrange));

    private const double COLUMN_GAP = 32;
    private const double ROW_GAP = 24;
    // Room for the lines around the outer screens.
    private const double EDGE = 12;
    private const int MAXIMUM_ATTEMPTS = 10;
    private const double CORNER_RADIUS = 12;

    // The same colors as in ScreenStyle.
    private static readonly Color _selectedColor = Colors.Yellow;
    private static readonly Color _hoveredColor = Color.FromRgb(0x90, 0xD9, 0xFA);

    private static readonly Pen _line = CreateLine(Color.FromRgb(0x67, 0x89, 0xA5));
    private static readonly Pen _selectedLine = CreateLine(_selectedColor);
    private static readonly Pen _hoveredLine = CreateLine(_hoveredColor);
    // The wide one first. Together they fade out in two steps.
    private static readonly Pen[] _selectedGlow = [CreateGlow(_selectedColor, 14, 0.16), CreateGlow(_selectedColor, 9, 0.28)];
    private static readonly Pen[] _hoveredGlow = [CreateGlow(_hoveredColor, 14, 0.16), CreateGlow(_hoveredColor, 9, 0.28)];

    private double[] _columnWidths = [];
    // Above and below the middle of the pictures, because not every name has the same number of lines.
    private double[] _rowTops = [];
    private double[] _rowBottoms = [];
    // Null when the screens moved. Finding them takes too long to do for every move of the mouse.
    private List<(PlaceConnection Connection, IReadOnlyList<Point> Points)>? _lines;
    private int _hovered = -1;

    public AreaOverviewPanel()
    {
        AddHandler(ListBoxItem.SelectedEvent, new RoutedEventHandler((_, _) => InvalidateVisual()));
        AddHandler(ListBoxItem.UnselectedEvent, new RoutedEventHandler((_, _) => InvalidateVisual()));
    }

    public IReadOnlyList<PlaceConnection>? Connections
    {
        get => (IReadOnlyList<PlaceConnection>?)GetValue(ConnectionsProperty);
        set => SetValue(ConnectionsProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        List<(UIElement Child, PlaceOption Place)> places = GetPlaces();

        if (places.Count == 0)
        {
            return new Size();
        }

        _columnWidths = new double[places.Max(item => item.Place.Column) + 1];
        int rows = places.Max(item => item.Place.Row) + 1;
        Size largest = new(
            Math.Max(0, (availableSize.Width - 2 * EDGE - COLUMN_GAP * (_columnWidths.Length - 1)) / _columnWidths.Length),
            Math.Max(0, (availableSize.Height - 2 * EDGE - ROW_GAP * (rows - 1)) / rows));
        Size size = MeasurePlaces(places, rows, largest);

        // A row can be higher than its screens, when a small picture has a long name. A picture only gets smaller when the height is what limits it, so once is not always enough.
        for (int attempt = 0; attempt < MAXIMUM_ATTEMPTS && size.Height > availableSize.Height; attempt++)
        {
            largest.Height = Math.Max(0, largest.Height - (size.Height - availableSize.Height) / rows);
            size = MeasurePlaces(places, rows, largest);
        }

        return size;
    }

    private Size MeasurePlaces(List<(UIElement Child, PlaceOption Place)> places, int rows, Size largest)
    {
        Array.Clear(_columnWidths);
        _rowTops = new double[rows];
        _rowBottoms = new double[rows];

        foreach ((UIElement child, PlaceOption place) in places)
        {
            child.Measure(largest);
            double middle = GetMiddleOfPicture(child);
            _columnWidths[place.Column] = Math.Max(_columnWidths[place.Column], child.DesiredSize.Width);
            _rowTops[place.Row] = Math.Max(_rowTops[place.Row], middle);
            _rowBottoms[place.Row] = Math.Max(_rowBottoms[place.Row], child.DesiredSize.Height - middle);
        }

        return new Size(2 * EDGE + _columnWidths.Sum() + COLUMN_GAP * (_columnWidths.Length - 1), 2 * EDGE + _rowTops.Sum() + _rowBottoms.Sum() + ROW_GAP * (rows - 1));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach ((UIElement child, PlaceOption place) in GetPlaces())
        {
            Point center = GetCenter(place);
            child.Arrange(new Rect(new Point(center.X - child.DesiredSize.Width / 2, center.Y - GetMiddleOfPicture(child)), child.DesiredSize));
        }

        // The lines move along with the screens, and another screen can be below the mouse.
        _lines = null;
        _hovered = GetHovered();
        InvalidateVisual();

        return finalSize;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        List<UIElement> screens = GetPlaces().Select(item => item.Child).ToList();
        _lines ??= FindLines(screens.Select(CreateTile).ToList());
        int selected = screens.FindIndex(screen => screen is ListBoxItem { IsSelected: true });

        // The highlighted lines last, so they are on top where lines cross.
        foreach ((Pen pen, IReadOnlyList<Point> points) in _lines.Select(line => (Pen: GetPen(line.Connection), line.Points)).OrderBy(line => line.Pen == _hoveredLine ? 2 : line.Pen == _selectedLine ? 1 : 0))
        {
            if (points.Count == 0)
            {
                continue;
            }

            // One shape, so the glow is not brighter in the corners.
            StreamGeometry line = new();

            using (StreamGeometryContext context = line.Open())
            {
                List<Point> corners = [Extend(points[0], points[1]), .. points.Skip(1).SkipLast(1), Extend(points[^1], points[^2])];
                context.BeginFigure(corners[0], false, false);

                for (int index = 1; index < corners.Count - 1; index++)
                {
                    AddCorner(context, corners[index - 1], corners[index], corners[index + 1]);
                }

                context.LineTo(corners[^1], true, false);
            }

            if (pen != _line)
            {
                foreach (Pen glow in pen == _hoveredLine ? _hoveredGlow : _selectedGlow)
                {
                    drawingContext.DrawGeometry(null, glow, line);
                }
            }

            drawingContext.DrawGeometry(null, pen, line);
        }

        Pen GetPen(PlaceConnection connection) => connection switch
        {
            _ when IsOf(connection, _hovered) => _hoveredLine,
            _ when IsOf(connection, selected) => _selectedLine,
            _ => _line
        };

        // A bit below the frame of the picture, so there is no gap.
        static Point Extend(Point end, Point before)
        {
            Vector direction = end - before;
            direction.Normalize();

            return end + 2 * direction;
        }

        // Two corners close to each other share the line between them, so each can use half of it.
        static void AddCorner(StreamGeometryContext context, Point before, Point corner, Point after)
        {
            Vector start = before - corner;
            Vector end = after - corner;
            double radius = Math.Min(CORNER_RADIUS, Math.Min(start.Length, end.Length) / 2);
            start.Normalize();
            end.Normalize();
            context.LineTo(corner + radius * start, true, true);
            context.QuadraticBezierTo(corner, corner + radius * end, true, true);
        }

        static bool IsOf(PlaceConnection connection, int screen) => connection.From == screen || connection.To == screen;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        SetHovered(GetHovered());
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        SetHovered(-1);
    }

    private int GetHovered() => GetPlaces().FindIndex(item => item.Child.IsMouseOver);

    private void SetHovered(int screen)
    {
        if (screen != _hovered)
        {
            _hovered = screen;

            InvalidateVisual();
        }
    }

    private List<(PlaceConnection Connection, IReadOnlyList<Point> Points)> FindLines(IReadOnlyList<ScreenTile> tiles)
    {
        ConnectionRouter router = new(tiles, RenderSize);

        // The straight lines first, because the later ones go around the lines before them.
        return (Connections ?? []).Where(connection => connection.From < tiles.Count && connection.To < tiles.Count)
            .OrderByDescending(connection => IsAcross(tiles[connection.From].Picture, tiles[connection.To].Picture))
            .ThenBy(connection => GetDistance(tiles[connection.From].Picture, tiles[connection.To].Picture))
            .Select(connection => (connection, router.Connect(connection)))
            .ToList();
    }

    private ScreenTile CreateTile(UIElement child)
    {
        return new ScreenTile(GetArea("Frame") ?? child.TransformToAncestor(this).TransformBounds(new Rect(child.RenderSize)), GetArea("Label") ?? Rect.Empty);

        Rect? GetArea(string name) => FindPart(child, name) is { } part
            ? part.TransformToAncestor(this).TransformBounds(new Rect(part.RenderSize))
            : null;
    }

    private List<(UIElement Child, PlaceOption Place)> GetPlaces() =>
        InternalChildren.OfType<FrameworkElement>().Where(child => child.DataContext is PlaceOption).Select(child => ((UIElement)child, (PlaceOption)child.DataContext)).ToList();

    /// <param name="name">Of a part in ScreenStyle.</param>
    private static FrameworkElement? FindPart(UIElement child, string name) => child is Control { Template: { } template } control ? template.FindName(name, control) as FrameworkElement : null;

    private static double GetMiddleOfPicture(UIElement child) => (child.DesiredSize.Height - (FindPart(child, "Label")?.DesiredSize.Height ?? 0)) / 2;

    /// <returns>True for two screens in the same row or column. Their middles can differ a few pixels by rounding.</returns>
    private static bool IsAcross(Rect from, Rect to) => Math.Abs(from.Left + from.Right - to.Left - to.Right) < 8 || Math.Abs(from.Top + from.Bottom - to.Top - to.Bottom) < 8;

    private static double GetDistance(Rect from, Rect to) => Math.Abs(from.Left + from.Right - to.Left - to.Right) + Math.Abs(from.Top + from.Bottom - to.Top - to.Bottom);

    /// <returns>The middle of the picture.</returns>
    private Point GetCenter(PlaceOption place) => new(
        EDGE + _columnWidths.Take(place.Column).Sum() + place.Column * COLUMN_GAP + _columnWidths[place.Column] / 2,
        EDGE + _rowTops.Take(place.Row + 1).Sum() + _rowBottoms.Take(place.Row).Sum() + place.Row * ROW_GAP);

    private static Pen CreateLine(Color color)
    {
        Pen line = new(new SolidColorBrush(color), 4);
        line.Freeze();

        return line;
    }

    private static Pen CreateGlow(Color color, double thickness, double opacity)
    {
        Pen glow = new(new SolidColorBrush(color) { Opacity = opacity }, thickness) { LineJoin = PenLineJoin.Round };
        glow.Freeze();

        return glow;
    }
}