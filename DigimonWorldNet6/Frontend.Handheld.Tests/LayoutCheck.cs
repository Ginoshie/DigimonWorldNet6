using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Handheld.Controls;

namespace Frontend.Handheld.Tests;

/// <summary>Finds texts that the user cannot read completely, and buttons that are not completely on the screen.</summary>
public static class LayoutCheck
{
    // Rounding of the layout.
    private const double TOLERANCE = 1;

    public static IEnumerable<string> FindProblems(Visual root) => root.GetVisualDescendants().OfType<TextBlock>()
        // The labels on the map are still moving to their place.
        .Where(block => block.IsEffectivelyVisible && block.FindAncestorOfType<Canvas>() == null && !string.IsNullOrWhiteSpace(block.Text))
        .SelectMany(block => FindProblems(block, root).Select(problem => $"'{block.Text}' {problem}"))
        .Concat(root.GetVisualDescendants().OfType<Narrator>().Where(NeedsScrolling).Select(narrator => $"'{narrator.Text}' does not fit in the text box"))
        .Concat(root.GetVisualDescendants().OfType<Button>().Where(button => SticksOut(button, root)).Select(button => $"the button '{button.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text}' sticks out of the screen"))
        .Concat(root.GetVisualDescendants().OfType<ScrollViewer>().Where(HidesScrollBar).Select(_ => "a scrollbar is cut off"));

    private static bool HidesScrollBar(ScrollViewer viewer) =>
        viewer.IsEffectivelyVisible
        && viewer.Extent.Height > viewer.Viewport.Height + TOLERANCE
        && viewer.GetVisualAncestors().Any(parent => parent.ClipToBounds && viewer.TranslatePoint(new Point(viewer.Bounds.Width, 0), parent) is { } corner && corner.X > parent.Bounds.Width + TOLERANCE);

    private static bool SticksOut(Button button, Visual root) =>
        button.IsEffectivelyVisible
        && !button.GetVisualAncestors().OfType<ScrollContentPresenter>().Any(viewer => viewer.CanHorizontallyScroll)
        && button.TransformToVisual(root) is { } transform
        && new Rect(button.Bounds.Size).TransformToAABB(transform) is var bounds
        && (bounds.X < -TOLERANCE || bounds.Right > root.Bounds.Width + TOLERANCE);

    // It can scroll, but nobody expects that in a text box.
    private static bool NeedsScrolling(Narrator narrator) =>
        narrator.IsEffectivelyVisible && narrator.GetVisualDescendants().OfType<ScrollViewer>().First() is var viewer && viewer.Extent.Height > viewer.Viewport.Height + TOLERANCE;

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