using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;

/// <summary>The labels on the map of a screen. The ones of the row under the mouse flash (<see cref="Behaviors.HighlightLabelBehavior"/>).</summary>
public sealed class MapLabelsViewModelComponent : BaseViewModel
{
    private const double LABEL_HEIGHT = 17;
    // The same as in SharedSpotTemplate.
    private const double SPOT_SIZE = 10;
    // Between a label and the edge of the map.
    private const double EDGE_MARGIN = 5;
    // How much free space there must be around the nearest place before a label goes back to it.
    private const double SPACE_TO_RETURN = 60;
    // Without this, two labels right above each other can still count as overlapping, and the search never ends.
    private const double ROUNDING = 0.01;
    // The empty edge of an icon, which a label may cover.
    private const double ICON_EDGE = 2;
    // How far apart the places are that are tried next to an icon.
    private const double SEARCH_STEP = 2;

    private List<MapLabel> _itemLabels = [];
    private string? _highlightedKey;

    public IReadOnlyList<MapLabel> Labels
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <param name="key">The name in the list. Null to stop.</param>
    public void Highlight(string? key)
    {
        _highlightedKey = key;
        UpdateHighlight();
    }

    /// <param name="items">Every item with the middle of its icon. Items on the same spot each have their own label.</param>
    public void SetItems(IEnumerable<(string Name, double Left, double Top)> items, bool areShown)
    {
        List<MapLabel> labels = items.Distinct()
            .Select(item => new MapLabel(item.Name, item.Name) { IconSize = ScreenRows.ITEM_ICON_SIZE, IconLeft = item.Left, IconTop = item.Top })
            .ToList();

        // New labels would start to flash all over again.
        if (!labels.Select(ToSpot).SequenceEqual(_itemLabels.Select(ToSpot)))
        {
            _itemLabels = labels;
        }

        foreach (MapLabel label in _itemLabels)
        {
            label.IsShown = areShown;
        }

        static (string, double, double) ToSpot(MapLabel label) => (label.Key, label.IconLeft, label.IconTop);
    }

    /// <summary>Puts every label right below its icon, or in the nearest free place below or above it. When there is no room next to an icon that stands still, its label goes beside it.</summary>
    /// <param name="spots">The markers of the places that several Digimon share.</param>
    public void Place(IReadOnlyList<DigimonMarker> digimon, double mapWidth, double mapHeight, IReadOnlyList<SharedSpot>? spots = null)
    {
        foreach (DigimonMarker marker in digimon)
        {
            marker.Label.IconLeft = marker.Left;
            marker.Label.IconTop = marker.Top;
        }

        List<MapLabel> labels = [.. _itemLabels, .. digimon.Select(marker => marker.Label)];

        if (!labels.SequenceEqual(Labels))
        {
            Labels = labels;
        }

        UpdateHighlight();

        // What a label may not cover: the icons of what stands still, and the labels that already have a place.
        List<Rect> taken = _itemLabels.Concat(digimon.Where(marker => marker.StandsStill).Select(marker => marker.Label)).Select(label => new Rect(label.IconLeft - label.IconSize / 2 + ICON_EDGE, label.IconTop - label.IconSize / 2 + ICON_EDGE, label.IconSize - ICON_EDGE * 2, label.IconSize - ICON_EDGE * 2))
            .Concat((spots ?? []).Select(spot => new Rect(spot.Position.X - SPOT_SIZE / 2, spot.Position.Y - SPOT_SIZE / 2, SPOT_SIZE, SPOT_SIZE)))
            .Distinct()
            .ToList();

        HashSet<MapLabel> standing = [.. _itemLabels, .. digimon.Where(marker => marker.StandsStill).Select(marker => marker.Label)];
        // The middle of the label that gets its place now.
        double left = 0;

        // The items and the Digimon that stand still go first, so their labels stay in place while the others walk past. A hidden label takes no space from the others.
        foreach (MapLabel label in _itemLabels.OrderBy(label => label.IconTop).Concat(digimon.OrderByDescending(marker => marker.StandsStill).Select(marker => marker.Label)).OrderByDescending(label => label.IsShown))
        {
            double halfWidth = label.Width / 2;
            double firstLeft = halfWidth + EDGE_MARGIN;
            left = Math.Clamp(label.IconLeft, firstLeft, Math.Max(firstLeft, mapWidth - firstLeft));

            label.Offset = FindOffset(label);
            double top = label.IconTop + label.Offset.Value;

            if (standing.Contains(label) && !IsNextToIcon(label, label.Offset.Value) && (FindPlaceBeside(label) ?? FindPlaceNearby(label, label.Offset.Value)) is { } offsetNearby)
            {
                top = label.IconTop + offsetNearby;
            }

            label.Left = left;
            label.Top = top;

            if (label.IsShown)
            {
                taken.Add(new Rect(label.Left - halfWidth, label.Top, halfWidth * 2, LABEL_HEIGHT));
            }
        }

        // A label moves along with its icon as long as its place is free. Otherwise the label of a Digimon that walks past another label keeps jumping up and down.
        double FindOffset(MapLabel label)
        {
            double offsetBelow = label.IconSize / 2;
            double offsetAbove = -offsetBelow - LABEL_HEIGHT;

            if (label.Offset is { } current && IsFree(label, current, 0))
            {
                if (IsNextToIcon(label, current) || !IsFree(label, offsetBelow, SPACE_TO_RETURN) && !IsFree(label, offsetAbove, SPACE_TO_RETURN))
                {
                    return current;
                }
            }

            double below = FindFreeTop(label, label.IconTop + offsetBelow, 1) - label.IconTop;
            double above = FindFreeTop(label, label.IconTop + offsetAbove, -1) - label.IconTop;
            bool belowFits = label.IconTop + below + LABEL_HEIGHT <= mapHeight - EDGE_MARGIN;

            // The other side must be a lot closer, or the label goes back and forth between two sides that are almost as good.
            double advantageOfBelow = label.Offset switch
            {
                null => ROUNDING,
                > 0 => LABEL_HEIGHT,
                _ => -LABEL_HEIGHT
            };

            return label.IconTop + above < EDGE_MARGIN || belowFits && below - offsetBelow <= offsetAbove - above + advantageOfBelow ? below : above;
        }

        static bool IsNextToIcon(MapLabel label, double offset) => offset == label.IconSize / 2 || offset == -label.IconSize / 2 - LABEL_HEIGHT;

        // Better than below or above another icon, also when it is a bit higher or lower than its own. Not for the ones that walk, because their labels would jump around them.
        double? FindPlaceBeside(MapLabel label)
        {
            double distance = (label.IconSize + label.Width) / 2;
            double usual = left;

            for (double shift = 0; shift <= LABEL_HEIGHT / 2; shift += SEARCH_STEP)
            {
                foreach (double offset in (double[])[-LABEL_HEIGHT / 2 - shift, -LABEL_HEIGHT / 2 + shift])
                {
                    foreach (double place in (double[])[label.IconLeft + distance, label.IconLeft - distance])
                    {
                        left = place;

                        if (IsInside(label) && IsFree(label, offset, 0))
                        {
                            return offset;
                        }
                    }
                }
            }

            left = usual;

            return null;
        }

        // Below or above its icon, but moved to the side until it is free. When it can't touch the icon, it goes further away, but not as far as its usual place.
        double? FindPlaceNearby(MapLabel label, double usualOffset)
        {
            double usual = left;
            double below = label.IconSize / 2;
            double above = -below - LABEL_HEIGHT;
            double usualGap = usualOffset > 0 ? usualOffset - below : above - usualOffset;

            for (double gap = -ICON_EDGE; gap < usualGap; gap += SEARCH_STEP)
            {
                for (double shift = 0; shift <= below + label.Width / 2 + gap; shift += SEARCH_STEP)
                {
                    foreach (double offset in (double[])[below + gap, above - gap])
                    {
                        foreach (double place in (double[])[label.IconLeft + shift, label.IconLeft - shift])
                        {
                            left = place;

                            if (IsInside(label) && IsFree(label, offset, 0))
                            {
                                return offset;
                            }
                        }
                    }
                }
            }

            left = usual;

            return null;
        }

        bool IsInside(MapLabel label) => left - label.Width / 2 >= EDGE_MARGIN && left + label.Width / 2 <= mapWidth - EDGE_MARGIN;

        bool IsFree(MapLabel label, double offset, double space)
        {
            double top = label.IconTop + offset;

            return top >= EDGE_MARGIN && top + LABEL_HEIGHT <= mapHeight - EDGE_MARGIN && !FindCovered(label, top, space).HasValue;
        }

        Rect? FindCovered(MapLabel label, double top, double space)
        {
            double distance = label.Width / 2 + space - ROUNDING;

            return taken.Where(other => other.Left < left + distance && other.Right > left - distance && other.Top < top + LABEL_HEIGHT + space - ROUNDING && other.Bottom > top - space + ROUNDING)
                .Select(other => (Rect?)other)
                .FirstOrDefault();
        }

        double FindFreeTop(MapLabel label, double top, int direction)
        {
            while (FindCovered(label, top, 0) is { } other)
            {
                top = direction > 0 ? other.Bottom : other.Top - LABEL_HEIGHT;
            }

            return top;
        }
    }

    private void UpdateHighlight()
    {
        foreach (MapLabel label in Labels)
        {
            label.IsHighlighted = label.Key == _highlightedKey;
        }
    }
}