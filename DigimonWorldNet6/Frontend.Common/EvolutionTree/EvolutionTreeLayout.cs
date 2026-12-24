using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Shared.Enums;

namespace DigimonWorld.Frontend.Common.EvolutionTree;

/// <summary>A Digimon in the tree, with the top left corner of its button.</summary>
public sealed record EvolutionTreeNode(DigimonName Digimon, double X, double Y);

/// <param name="PathData">The line in the notation that both SVG and WPF read.</param>
/// <param name="Color">As #RRGGBB.</param>
/// <param name="DarkColor">For the wider line underneath.</param>
public sealed record EvolutionTreeConnection(string PathData, string Color, string DarkColor);

/// <summary>
/// Where the Digimon and the lines between them go: the current Digimon on the left, its evolutions in a column on the right.
/// </summary>
public sealed class EvolutionTreeLayout
{
    public const double WIDTH = 400;
    public const double HEIGHT = 340;
    public const double NODE_SIZE = 46;

    private const double ROW_HEIGHT = 51;
    private const double COLUMN_CENTER = HEIGHT / 2.0 + 6;
    private const double COLUMN_NODE_HEIGHT = 58;
    private const double LINE_SPACING = 6;
    private const double CURRENT_X = 91;
    private const double CURRENT_Y = 147;
    private const double EVOLUTIONS_X = 251;

    // How far a line runs straight before it bends. The outer lines bend first, so lines do not cross.
    private const double INNER = 0.52;
    private const double MIDDLE = 0.26;
    private const double OUTER = 0;
    private const double TARGET_STUB = 0.16;

    private static readonly Line _yellow = new(0xE8, 0xA8, 0x35, OUTER);
    private static readonly Line _green = new(0x6D, 0xC5, 0x6D, INNER);
    private static readonly Line _lightBlue = new(0x5E, 0xD6, 0xD6, INNER);
    private static readonly Line _blue = new(0x4A, 0x9F, 0xC5, INNER);
    private static readonly Line _pink = new(0xBB, 0x7A, 0xD6, OUTER);
    private static readonly Line _red = new(0xC5, 0x4A, 0x4A, OUTER);

    private EvolutionTreeLayout(IReadOnlyList<EvolutionTreeNode> nodes, IReadOnlyList<EvolutionTreeConnection> connections)
    {
        Nodes = nodes;
        Connections = connections;
    }

    /// <summary>The current Digimon first, then its evolutions from top to bottom.</summary>
    public IReadOnlyList<EvolutionTreeNode> Nodes { get; }

    public IReadOnlyList<EvolutionTreeConnection> Connections { get; }

    public static EvolutionTreeLayout Create(DigimonName current, IReadOnlyList<DigimonName> evolutions)
    {
        double top = COLUMN_CENTER - ((evolutions.Count - 1) * ROW_HEIGHT + COLUMN_NODE_HEIGHT) / 2;
        List<EvolutionTreeNode> targets = evolutions.Select((digimon, index) => new EvolutionTreeNode(digimon, EVOLUTIONS_X, top + index * ROW_HEIGHT)).ToList();
        Line[] lines = GetLines(evolutions.Count);
        double firstOffset = -((evolutions.Count - 1) * LINE_SPACING) / 2;

        return new EvolutionTreeLayout(
            [new EvolutionTreeNode(current, CURRENT_X, CURRENT_Y), .. targets],
            targets.Select((target, index) => Connect(target, lines[index], firstOffset + index * LINE_SPACING)).ToList());
    }

    private static Line[] GetLines(int count) => count switch
    {
        0 => [],
        1 => [_lightBlue],
        2 => [_lightBlue, _blue],
        3 => [_green with { Stub = MIDDLE }, _lightBlue, _blue with { Stub = MIDDLE }],
        4 => [_yellow with { Stub = MIDDLE }, _green, _lightBlue, _blue with { Stub = MIDDLE }],
        5 => [_yellow, _green, _lightBlue, _blue, _pink],
        6 => [_yellow, _green with { Stub = MIDDLE }, _lightBlue, _blue, _pink with { Stub = MIDDLE }, _red],
        _ => throw new ArgumentOutOfRangeException(nameof(count), count, "A Digimon has at most 6 evolutions")
    };

    private static EvolutionTreeConnection Connect(EvolutionTreeNode target, Line line, double offset)
    {
        const double HALF_NODE = NODE_SIZE / 2;
        const double SOURCE_EDGE = CURRENT_X + NODE_SIZE;
        const double GAP = EVOLUTIONS_X - SOURCE_EDGE;

        double startY = CURRENT_Y + HALF_NODE + offset;
        double endY = target.Y + HALF_NODE;

        // From the center of the current Digimon, so the start of the line is hidden behind its button.
        string pathData = string.Create(CultureInfo.InvariantCulture,
            $"M {CURRENT_X + HALF_NODE},{startY} L {SOURCE_EDGE + GAP * line.Stub},{startY} L {EVOLUTIONS_X - GAP * TARGET_STUB},{endY} L {EVOLUTIONS_X},{endY}");

        return new EvolutionTreeConnection(pathData, line.ToHex(1), line.ToHex(0.45));
    }

    private sealed record Line(byte Red, byte Green, byte Blue, double Stub)
    {
        public string ToHex(double brightness) => $"#{(byte)(Red * brightness):X2}{(byte)(Green * brightness):X2}{(byte)(Blue * brightness):X2}";
    }
}