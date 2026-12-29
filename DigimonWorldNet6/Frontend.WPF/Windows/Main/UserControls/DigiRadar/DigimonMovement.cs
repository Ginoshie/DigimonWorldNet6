using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>How a Digimon moves, drawn on the map in the same color as its label.</summary>
/// <param name="Route">The line it walks along (<see cref="RouteLine"/>). Empty when it stays in its place.</param>
/// <param name="ChargeArea">The corners of the area in which it runs to the player. Empty when it never does.</param>
public sealed record DigimonMovement(PointCollection Route, PointCollection ChargeArea, Brush Color)
{
    private static readonly IReadOnlyList<Brush> _colors = new[] { "#FFD84A", "#5CD6FF", "#FF7AD9", "#7CFC00", "#FF9A3C", "#C8A2FF", "#FF5C5C", "#8CFFD2" }.Select(CreateBrush).ToList();

    /// <returns>Another color for every Digimon on the map.</returns>
    public static Brush GetColor(int index) => _colors[index % _colors.Count];

    private static Brush CreateBrush(string color)
    {
        SolidColorBrush brush = new((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();

        return brush;
    }
}