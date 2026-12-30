using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using DigimonWorld.Frontend.Common.DigiRadar;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.MemoryValues.World;
using Shared.Enums;

namespace DigimonWorld.Frontend.Handheld.Conversion;

/// <summary>The converters for the bindings, used with x:Static.</summary>
public static class Convert
{
    private static readonly IBrush _met = Brush.Parse("#7CFC00");
    private static readonly IBrush _notMet = Brush.Parse("#FF7A6B");
    private static readonly IBrush _darkEdge = Brush.Parse("#060100");
    private static readonly IBrush _text = Brush.Parse("#D6D6D8");

    public static FuncValueConverter<string?, Bitmap?> Image { get; } = new(path => string.IsNullOrEmpty(path) ? null : HandheldPlatform.GetImage(path));

    public static FuncValueConverter<Item, Bitmap?> ItemIcon { get; } = new(item => HandheldPlatform.GetImage(ImagePath.ItemIcon(item!.Id, item.Name)));

    public static FuncValueConverter<DigimonName, Bitmap?> DigimonIcon { get; } = new(digimon => HandheldPlatform.GetImage(ImagePath.DigimonIcon(digimon.ToString())));

    /// <summary>What the calculator answers. There is no picture before the first answer.</summary>
    public static FuncValueConverter<EvolutionResult, Bitmap?> EvolutionArt { get; } = new(result => HandheldPlatform.GetImage($"Images/Digimon/{result}.png"));

    public static FuncValueConverter<IReadOnlyList<MapPoint>?, IList<Point>> Points { get; } = new(points => points?.Select(point => new Point(point.X, point.Y)).ToList() ?? []);

    public static FuncValueConverter<string?, IBrush> Color { get; } = new(color => color == null ? Brushes.White : Brush.Parse(color));

    public static FuncValueConverter<string?, Geometry?> PathData { get; } = new(data => string.IsNullOrEmpty(data) ? null : StreamGeometry.Parse(data!));

    public static FuncValueConverter<bool, double> HereOpacity { get; } = new(isHere => isHere ? 1 : ScreenRows.NOT_HERE_OPACITY);

    /// <summary>The arrow of a bar turns along with what slides out from under it.</summary>
    public static FuncValueConverter<double, ITransform?> ArrowTurn { get; } = new(progress => new RotateTransform(90 * progress));

    /// <summary>The frame of a screen on the Digi-Map, from that screen and the selected one.</summary>
    public static FuncMultiValueConverter<object?, IBrush> PlaceFrame { get; } = new(places => places.Distinct().Count() == 1 ? Brushes.Yellow : _darkEdge);

    /// <summary>The color of a requirement. Null when the evolution does not have it.</summary>
    public static FuncValueConverter<bool?, IBrush> Requirement { get; } = new(isMet => isMet switch { true => _met, false => _notMet, null => _text });

    public static FuncValueConverter<MoveStatus, IBrush> MoveColor { get; } = new(status => status == MoveStatus.CanLearn ? _met : _text);

    public static FuncValueConverter<MoveStatus, double> MoveOpacity { get; } = new(status => status == MoveStatus.CannotLearn ? 0.4 : 1);

    /// <summary>The name of a move, with the chance to learn it, or a check mark when the partner knows it.</summary>
    public static FuncValueConverter<EnemyMove?, string> MoveText { get; } = new(move => move?.Status switch
    {
        null => string.Empty,
        MoveStatus.CanLearn => $"{move.Name} {move.Chance}%",
        MoveStatus.Learned => $"{move.Name} (known)",
        _ => move.Name
    });
}