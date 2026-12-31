using DigimonWorld.Frontend.Common.ViewModelComponents;
using System;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Windows.Input;
using System.Windows.Media.Animation;
using DigimonWorld.Frontend.WPF.Controls;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using ReactiveUI;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.Panes;

/// <summary>A pane that slides out from under the page. It is only there on the pages that use it, and is closed when the user opens another page.</summary>
public abstract class BottomPaneBaseViewModel : PaneBaseViewModel, IDisposable
{
    private const double PANEL_OPENED_X_OFFSET = -12;
    private const double LABEL_HEIGHT = 50;
    // As wide as the label, so the labels of the two panes touch each other.
    private const double PUSH_DISTANCE = 215;

    private readonly double _height;
    private readonly double _pushedOffset;

    /// <param name="height">Without the label.</param>
    /// <param name="isOnTheRight">Whether the pages that use the pane are to the right of those of the other one. Its label comes from there, and leaves in that direction.</param>
    protected BottomPaneBaseViewModel(bool isEnabled, double height, bool isOnTheRight)
    {
        _height = height;
        _pushedOffset = isOnTheRight ? PUSH_DISTANCE : -PUSH_DISTANCE;

        ToggleBottomPaneCommand = new CommandHandler(ToggleBottomPane);
        PaneEnabled = isEnabled;
        PaneOffset = isEnabled ? -_height : HiddenOffset;
        PaneIsHidden = !isEnabled;

        this.WhenAnyValue(x => x.PaneIsOpen)
            .Merge(this.WhenAnyValue(x => x.PaneEnabled))
            .Merge(this.WhenAnyValue(x => x.OtherPane!.PaneEnabled))
            .Select(_ => GetPlace())
            .DistinctUntilChanged()
            .Select(place => MoveTo(place).Concat(Observable.Return<Action>(() => PaneIsMoving = false)))
            .Switch()
            .Subscribe(show => show())
            .DisposeWith(Disposables);

    }

    private enum Place
    {
        Hidden,
        Closed,
        Open,

        /// <summary>The label of the other pane took the place of the label.</summary>
        PushedAway
    }

    protected CompositeDisposable Disposables { get; } = new();

    public ICommand ToggleBottomPaneCommand { get; }

    /// <summary>The pane that uses the same place. When this one appears, its label pushes the label of the other one away.</summary>
    public BottomPaneBaseViewModel? OtherPane
    {
        get;
        set => SetField(ref field, value);
    }

    /// <summary>Whether the open page uses the pane.</summary>
    public bool PaneEnabled
    {
        get;
        set
        {
            if (SetField(ref field, value))
            {
                if (!value)
                {
                    PaneIsOpen = false;
                }

                OnPaneChanged();
            }
        }
    }

    public bool PaneIsOpen
    {
        get;
        private set
        {
            if (SetField(ref field, value))
            {
                OnPaneChanged();
            }
        }
    }

    public double PaneOffset
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>How far the label is pushed to the side.</summary>
    public double LabelOffset
    {
        get;
        private set => SetField(ref field, value);
    }


    public double LabelOpacity
    {
        get;
        private set => SetField(ref field, value);
    } = 1;

    /// <summary>A closed pane takes no space in the window: a smaller window is drawn faster. At the start it still does, so the window opens where all panes fit.</summary>
    public bool PaneIsClosed
    {
        get;
        private set => SetField(ref field, value);
    }

    public bool PaneIsMoving
    {
        get;
        private set => SetField(ref field, value);
    }

    /// <summary>Whether the pane is completely behind the page, with its label.</summary>
    public bool PaneIsHidden
    {
        get;
        private set => SetField(ref field, value);
    }

    protected virtual void OnPaneChanged()
    {
    }

    // Behind the page, with its label.
    private double HiddenOffset => -_height - LABEL_HEIGHT;

    private bool PaneIsVisible => PaneOffset > -_height + 0.5;

    private void ToggleBottomPane() => PaneIsOpen = !PaneIsOpen;

    private Place GetPlace()
    {
        if (PaneEnabled)
        {
            return PaneIsOpen ? Place.Open : Place.Closed;
        }

        return !PaneIsHidden && OtherPane is { PaneEnabled: true } ? Place.PushedAway : Place.Hidden;
    }

    private IObservable<Action> MoveTo(Place place)
    {
        PaneIsMoving = true;

        // The user opens or closes the pane.
        if (PaneEnabled && !PaneIsHidden && LabelOffset == 0)
        {
            // The window gets its new size before the pane starts to move.
            PaneIsClosed &= place != Place.Open;

            return AnimateOffset(PaneOffset, place == Place.Open ? PANEL_OPENED_X_OFFSET : -_height).Select<double, Action>(offset => () => ShowPaneAt(offset));
        }

        // An open pane closes in the first half of the slide, and the label of the next one pushes its label away in the second half. So the next pane is there as soon as the page is.
        return place switch
        {
            Place.PushedAway => Slide(-_height, _pushedOffset, PaneIsVisible).Concat(Hide()),
            Place.Closed when PaneIsHidden && OtherPane is { PaneIsHidden: false } => PushOtherLabel(),
            Place.Hidden => Slide(HiddenOffset, LabelOffset).Concat(Hide()),
            Place.Open => Slide(PANEL_OPENED_X_OFFSET, 0),
            _ => Slide(-_height, 0)
        };
    }

    private IObservable<Action> PushOtherLabel()
    {
        MoveLabel(_pushedOffset);
        ShowPaneAt(-_height);

        return Slide(-_height, 0, OtherPane!.PaneIsVisible);
    }

    private IObservable<Action> Hide() => Observable.Return<Action>(() =>
    {
        ShowPaneAt(HiddenOffset);
        MoveLabel(0);
    });

    /// <summary>Moves the pane and its label together with the page: it starts and ends at the same moment, with the same speed in between.</summary>
    /// <param name="paneClosesFirst">Whether the pane moves in the first half, and the label in the second half.</param>
    private IObservable<Action> Slide(double paneTarget, double labelTarget, bool paneClosesFirst = false)
    {
        double paneStart = PaneOffset;
        double labelStart = LabelOffset;
        CubicEase easing = new() { EasingMode = EasingMode.EaseInOut };

        return AnimateFrames(SlidingPage.SlideDuration).Select<double, Action>(part => () => Show(part));

        void Show(double part)
        {
            double paneMoved = easing.Ease(paneClosesFirst ? Math.Min(part * 2, 1) : part);
            double labelMoved = easing.Ease(paneClosesFirst ? Math.Max(part * 2 - 1, 0) : part);
            MoveLabel(labelStart + (labelTarget - labelStart) * labelMoved);
            ShowPaneAt(paneStart + (paneTarget - paneStart) * paneMoved);
        }
    }

    private void MoveLabel(double offset)
    {
        LabelOffset = offset;
        // It stays clear for most of the way, so the user sees one label push the other.
        LabelOpacity = 1 - Math.Pow(Math.Abs(offset) / PUSH_DISTANCE, 3);
    }


    private void ShowPaneAt(double offset)
    {
        PaneOffset = offset;
        // Also in the first frame, where an opening pane is still in its place, or the window gets smaller again for a moment.
        PaneIsClosed = !PaneIsVisible && !PaneIsOpen;
        PaneIsHidden = offset < HiddenOffset + 0.5;
    }

    public void Dispose() => Disposables.Dispose();
}