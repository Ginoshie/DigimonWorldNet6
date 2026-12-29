using System;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Windows.Media;
using System.Windows.Threading;
using DigimonWorld.Frontend.Common.ViewModelComponents;

namespace DigimonWorld.Frontend.WPF.ViewModelComponents;

public class PaneBaseViewModel : BaseViewModel
{
    public const int ANIMATION_DURATION_IN_MS = 600;

    // The emulator can open a pane from another thread, but only this one has the frames.
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    protected IObservable<double> AnimateOffset(double start, double target, double durationInMs = ANIMATION_DURATION_IN_MS) =>
        AnimateFrames(TimeSpan.FromMilliseconds(durationInMs)).Select(part => start + (target - start) * (1 - Math.Pow(1 - part, 2)));

    /// <summary>Gives how far an animation is, from 0 to 1, once for every frame that is drawn. A timer of its own skips some frames and moves twice in others, which does not look smooth.</summary>
    protected IObservable<double> AnimateFrames(TimeSpan duration) => Observable.Create<double>(observer =>
    {
        TimeSpan? start = null;
        bool isStopped = false;

        // Showing a page or making the window larger takes a moment. The movement only starts after that, or its first part would be skipped.
        _dispatcher.BeginInvoke(DispatcherPriority.Input, () => CompositionTarget.Rendering += ShowFrame);

        return Disposable.Create(() => isStopped = true);

        // The time of the frame is also the one that a sliding page uses, so they are always equally far.
        void ShowFrame(object? sender, EventArgs e)
        {
            if (isStopped)
            {
                CompositionTarget.Rendering -= ShowFrame;
                return;
            }

            TimeSpan time = ((RenderingEventArgs)e).RenderingTime;
            start ??= time;
            double part = duration == TimeSpan.Zero ? 1 : Math.Min((time - start.Value) / duration, 1);
            observer.OnNext(part);

            if (part >= 1)
            {
                CompositionTarget.Rendering -= ShowFrame;
                observer.OnCompleted();
            }
        }
    });
}