using System.Diagnostics;
using System.Windows.Threading;
using NUnit.Framework;

namespace Frontend.WPF.Tests;

/// <summary>
/// Stand-in for the app's UI thread. Use from tests marked with [Apartment(ApartmentState.STA)].
/// </summary>
public static class UiThread
{
    public static void Initialize() => SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());

    public static void ProcessQueue() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    public static bool TryWaitUntil(Func<bool> condition, int timeoutSeconds = 10)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        while (!condition())
        {
            if (stopwatch.Elapsed.TotalSeconds > timeoutSeconds)
            {
                return false;
            }

            ProcessQueue();
            Thread.Sleep(10);
        }

        return true;
    }

    public static void WaitUntil(Func<bool> condition, string description)
    {
        if (!TryWaitUntil(condition))
        {
            Assert.Fail($"Timed out waiting until {description}.");
        }
    }
}