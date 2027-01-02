using System;
using System.ComponentModel;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>The tree and the evolutions do not fit next to each other, so there is a button for each.</summary>
public sealed class EvoTreePageViewModel : BaseViewModel, IDisposable
{
    private readonly IDisposable _connection;

    private bool _isConnected = LiveMemoryReader.Instance.Connected;

    public EvoTreePageViewModel()
    {
        ShowTreeCommand = new CommandHandler(() => TreeIsShown = true);
        ShowEvolutionsCommand = new CommandHandler(() => TreeIsShown = false);
        ExplainCommand = new RelayCommand<SpecialEvolutionInfo>(evolution => Explained = Explained == evolution ? null : evolution);

        RepeatIntroductionCommand = new CommandHandler(() => Explained = null);

        Tree.PropertyChanged += OnTreeChanged;

        _connection = EmulatorLinkEventHub.EmulatorConnectedObservable.ObserveOn(SynchronizationContext.Current!).Subscribe(isConnected =>
        {
            _isConnected = isConnected;
            OnPropertyChanged(nameof(GabumonText));
        });
    }

    public EvoTreeHelperViewModel Tree { get; } = new();

    public ICommand ShowTreeCommand { get; }

    public ICommand ShowEvolutionsCommand { get; }

    public ICommand ExplainCommand { get; }

    public ICommand RepeatIntroductionCommand { get; }

    public bool TreeIsShown
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(EvolutionsAreShown));
        }
    } = true;

    public bool EvolutionsAreShown => !TreeIsShown;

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
        : _isConnected ? GabumonEvoTreeHelperNarratorText.HANDHELD_CONNECTED_TEXT : GabumonEvoTreeHelperNarratorText.HANDHELD_NOT_CONNECTED_TEXT;

    public void Dispose()
    {
        _connection.Dispose();
        Tree.Dispose();
    }

    private void OnTreeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EvoTreeHelperViewModel.CurrentDigimon))
        {
            Explained = null;
        }
    }
}