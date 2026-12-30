using System;
using System.ComponentModel;
using System.Linq;
using System.Collections.Generic;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>The tree and the requirements do not fit next to each other, so there is a button for each.</summary>
public sealed class EvoTreePageViewModel : BaseViewModel, IDisposable
{
    private readonly IDisposable _connection;

    private bool _isConnected = LiveMemoryReader.Instance.Connected;

    public EvoTreePageViewModel()
    {
        ShowTreeCommand = new CommandHandler(() => TreeIsShown = true);
        ShowRequirementsCommand = new CommandHandler(() => TreeIsShown = false);
        ExplainCommand = new RelayCommand<SpecialEvolutionInfo>(evolution => Explained = Explained == evolution ? null : evolution);

        Tree.PropertyChanged += OnTreeChanged;

        _connection = EmulatorLinkEventHub.EmulatorConnectedObservable.ObserveOn(SynchronizationContext.Current!).Subscribe(isConnected =>
        {
            _isConnected = isConnected;
            OnPropertyChanged(nameof(GabumonText));
        });
    }

    public EvoTreeHelperViewModel Tree { get; } = new();

    public ICommand ShowTreeCommand { get; }

    public ICommand ShowRequirementsCommand { get; }

    public ICommand ExplainCommand { get; }

    public bool TreeIsShown
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(RequirementsAreShown));
        }
    } = true;

    public bool RequirementsAreShown => !TreeIsShown;

    public IReadOnlyList<CriteriaColumnViewModel> Evolutions =>
        new[] { Tree.Evolution1, Tree.Evolution2, Tree.Evolution3, Tree.Evolution4, Tree.Evolution5, Tree.Evolution6 }.OfType<CriteriaColumnViewModel>().ToList();

    /// <summary>The special evolution the user tapped. Null when there is none.</summary>
    public SpecialEvolutionInfo? Explained
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(GabumonText));
        }
    }

    public string GabumonText => Explained is { } evolution ? $"{evolution.Name}: {evolution.Description}"
        : _isConnected ? "Here you can see what your Digimon can evolve into. Go to Requirements to see which one you'll get.\n\nWant to know how to get a special evolution? Tap its picture on the right."
        : "Here you can see what a Digimon can evolve into. I'm the example, until you connect to your game.\n\nWant to know how to get a special evolution? Tap its picture on the right.";

    public void Dispose()
    {
        _connection.Dispose();
        Tree.Dispose();
    }

    private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName?.StartsWith("Evolution") == true)
        {
            OnPropertyChanged(nameof(Evolutions));
        }

        if (e.PropertyName == nameof(EvoTreeHelperViewModel.CurrentDigimon))
        {
            Explained = null;
        }
    }
}