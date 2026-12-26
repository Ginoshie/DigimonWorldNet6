using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess;
using MemoryAccess.MemoryValues.World;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.ItemSpawns;

public sealed class ItemSpawnsViewModel : BaseViewModel, IDisposable
{
    private readonly CompositeDisposable _disposables;

    public ItemSpawnsViewModel()
    {
        SynchronizationContext uiSynchronizationContext = SynchronizationContext.Current!;

        _disposables = new CompositeDisposable(
            EmulatorLinkEventHub.EmulatorConnectedObservable.Select(_ => Unit.Default)
                .Merge(EmulatorLinkEventHub.ItemSpawnsSynchronizedObservable)
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => Update()));

        Update();
    }

    public string Title
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>Why there are no items, or empty when there are.</summary>
    public string Message
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public IReadOnlyList<ItemSpawn> Spawns
    {
        get;
        private set
        {
            // The reader reads every screen twice. Showing the same list again would redraw the screen for nothing.
            if (!field.SequenceEqual(value))
            {
                SetField(ref field, value);
            }
        }
    } = [];

    private void Update()
    {
        if (!LiveMemoryReader.Instance.Connected)
        {
            Title = "Item Spawns";
            Message = "Connect to an emulator to see which items can appear on the screen you are on.";
            Spawns = [];
            return;
        }

        MemoryAccess.MemoryValues.World.ItemSpawns itemSpawns = LiveMemoryReader.Instance.ItemSpawns;

        Title = string.IsNullOrEmpty(itemSpawns.AreaName) ? "Item Spawns" : itemSpawns.AreaName;
        Spawns = itemSpawns.Spawns.OrderByDescending(spawn => spawn.Chance).ThenBy(spawn => spawn.Item).ToList();
        Message = Spawns.Count == 0 ? "No items can appear on this screen." : string.Empty;
    }

    public void Dispose() => _disposables.Dispose();
}