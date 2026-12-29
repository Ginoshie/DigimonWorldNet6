using System.Windows;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>A screen on the overview of the area: its picture, and the name below it.</summary>
public sealed record ScreenTile(Rect Picture, Rect Name);