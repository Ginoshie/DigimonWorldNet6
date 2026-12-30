using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;

namespace Frontend.Handheld.Tests;

/// <summary>Finds texts that the user cannot read completely.</summary>
public static class LayoutCheck
{
    // Rounding of the layout.
    private const double TOLERANCE = 1;

    public static IEnumerable<string> FindProblems(Visual root) => root.GetVisualDescendants().OfType<TextBlock>()
        // The labels on the map are still moving to their place.
        .Where(block => block.IsEffectivelyVisible && block.FindAncestorOfType<Canvas>() == null && !string.IsNullOrWhiteSpace(block.Text))
        .SelectMany(block => FindProblems(block, root).Select(problem => $"'{block.Text}' {problem}"));

    private static IEnumerable<string> FindProblems(TextBlock block, Visual root)
    {
        if (block.TextLayout.TextLines.Any(line => line.HasCollapsed))
        {
            yield return "is cut off";
        }

        if (block.TextLayout.Width > block.Bounds.Width + TOLERANCE || block.TextLayout.Height > block.Bounds.Height + TOLERANCE)
        {
            yield return $"needs {block.TextLayout.Width:0}x{block.TextLayout.Height:0} and has {block.Bounds.Width:0}x{block.Bounds.Height:0}";
        }

        bool canScroll = false;

        foreach (Visual parent in block.GetVisualAncestors().TakeWhile(parent => parent != root))
        {
            if (!(parent is Border or Button || parent.ClipToBounds) || block.TransformToVisual(parent) is not { } transform)
            {
                continue;
            }

            Rect text = new Rect(block.Bounds.Size).TransformToAABB(transform);

            // The user can scroll to it.
            if (parent is ScrollContentPresenter { CanHorizontallyScroll: true })
            {
                yield break;
            }

            if (text.X < -TOLERANCE || text.Right > parent.Bounds.Width + TOLERANCE)
            {
                yield return $"sticks out at the side of a {parent.GetType().Name}";
                yield break;
            }

            canScroll |= parent is ScrollContentPresenter;

            if (!canScroll && (text.Y < -TOLERANCE || text.Bottom > parent.Bounds.Height + TOLERANCE))
            {
                yield return $"sticks out at the top or bottom of a {parent.GetType().Name}";
                yield break;
            }
        }
    }
}