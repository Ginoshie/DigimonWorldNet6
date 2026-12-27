using System.Reactive.Disposables;
using System.Reactive.Linq;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues;

public abstract class MemoryValueSyncBase : IDisposable
{
    private readonly CompositeDisposable _compositeDisposable;
    private readonly SerialDisposable _updateDataSubscription = new();

    protected MemoryValueSyncBase()
    {
        _compositeDisposable = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorConnectedObservable.Subscribe(OnEmulatorConnected)
        );
    }

    protected virtual TimeSpan UpdateInterval => TimeSpan.FromSeconds(1);

    private void OnEmulatorConnected(bool isConnected) =>
        _updateDataSubscription.Disposable = isConnected ? Observable.Interval(UpdateInterval).Subscribe(OnInterval) : null;

    protected virtual void OnInterval(long count) => OnUpdateData();

    protected virtual void OnUpdateData()
    {
    }

    public void UpdateData() => OnUpdateData();

    public void Dispose()
    {
        _updateDataSubscription.Dispose();
        _compositeDisposable.Dispose();
    }
}