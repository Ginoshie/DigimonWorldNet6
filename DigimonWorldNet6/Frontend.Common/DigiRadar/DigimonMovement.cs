using System.Collections.Generic;

namespace DigimonWorld.Frontend.Common.DigiRadar;

/// <summary>How a Digimon moves, drawn on the map in the same color as its label.</summary>
/// <param name="Route">The line it walks along (<see cref="RouteLine"/>). Empty when it stays in its place.</param>
/// <param name="ChargeArea">The corners of the area in which it runs to the player. Empty when it never does.</param>
public sealed record DigimonMovement(IReadOnlyList<MapPoint> Route, IReadOnlyList<MapPoint> ChargeArea, string Color)
{
    private static readonly IReadOnlyList<string> _colors = ["#FFD84A", "#5CD6FF", "#FF7AD9", "#7CFC00", "#FF9A3C", "#C8A2FF", "#FF5C5C", "#8CFFD2"];

    /// <summary>"x,y x,y", which every UI framework can draw.</summary>
    public string RoutePoints => string.Join(' ', Route);

    public string ChargeAreaPoints => string.Join(' ', ChargeArea);

    /// <returns>Another color for every Digimon on the map.</returns>
    public static string GetColor(int index) => _colors[index % _colors.Count];
}