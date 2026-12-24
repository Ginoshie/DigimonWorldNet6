using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.WPF.Models;
using DigimonWorld.Frontend.WPF.Services;
using DigimonWorld.Frontend.WPF.ViewModelComponents;
using Domain;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Windows.Main.UserControls.HistoricEvolutionPicker;

public class HistoricEvolutionPickerViewModel : BaseViewModel, IDisposable
{
    private readonly CompositeDisposable? _disposables;

    public HistoricEvolutionPickerViewModel()
    {
        HistoricEvolutionClickedCommand = new RelayCommand<DigimonIcon>(UpdateHistoricEvolution);

        _disposables = new CompositeDisposable
        {
            UserConfigurationManager.CurrentEvolutionCalculatorConfig
                .Skip(1)
                .ObserveOn(SynchronizationContext.Current!)
                .Subscribe(_ => OnGameVariantChanged()),
            HistoricEvolutionEventHub.SyncFreshStageHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveFreshDigimonNames)),
            HistoricEvolutionEventHub.SyncInTrainingStageHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveInTrainingDigimonNames)),
            HistoricEvolutionEventHub.SyncRookieStageHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveRookieDigimonNames)),
            HistoricEvolutionEventHub.SyncChampionStageHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveChampionDigimonNames)),
            HistoricEvolutionEventHub.SyncUltimateStageHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveUltimateDigimonNames)),
            HistoricEvolutionEventHub.SyncAllStagesHistoricEvolutionsObservable.Subscribe(_ => SyncHistoricEvolutions(AllActiveDigimonNames()))
        };

        // The version can be detected in the background before the subscription is there.
        OnGameVariantChanged();
    }

    public ICommand HistoricEvolutionClickedCommand { get; }

    public IList<DigimonName> HistoricEvolutions => Session.HistoricEvolutions;

    public ObservableCollection<DigimonIcon> FreshStageIcons { get; } = CreateIcons(EvolutionStage.Fresh);

    public ObservableCollection<DigimonIcon> InTrainingStageIcons { get; } = CreateIcons(EvolutionStage.InTraining);

    public ObservableCollection<DigimonIcon> RookieStageIcons { get; } = CreateIcons(EvolutionStage.Rookie);

    public ObservableCollection<DigimonIcon> ChampionStageIcons
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = CreateIcons(EvolutionStage.Champion);

    public ObservableCollection<DigimonIcon> UltimateStageIcons
    {
        get;
        private set
        {
            field = value;
            OnPropertyChanged();
        }
    } = CreateIcons(EvolutionStage.Ultimate);

    private DigimonName[] AllActiveFreshDigimonNames => FreshStageIcons.Select(dn => dn.DigimonName).ToArray();
    private DigimonName[] AllActiveInTrainingDigimonNames => InTrainingStageIcons.Select(dn => dn.DigimonName).ToArray();
    private DigimonName[] AllActiveRookieDigimonNames => RookieStageIcons.Select(dn => dn.DigimonName).ToArray();
    private DigimonName[] AllActiveChampionDigimonNames => ChampionStageIcons.Select(dn => dn.DigimonName).ToArray();
    private DigimonName[] AllActiveUltimateDigimonNames => UltimateStageIcons.Select(dn => dn.DigimonName).ToArray();
    
    private DigimonName[] AllActiveDigimonNames() => FreshStageIcons.Select(dn => dn.DigimonName)
        .Concat(InTrainingStageIcons.Select(dn => dn.DigimonName))
        .Concat(RookieStageIcons.Select(dn => dn.DigimonName))
        .Concat(ChampionStageIcons.Select(dn => dn.DigimonName))
        .Concat(UltimateStageIcons.Select(dn => dn.DigimonName))
        .ToArray();

    private void UpdateHistoricEvolution(DigimonIcon digimonIcon)
    {
        if (!HistoricEvolutions.Remove(digimonIcon.DigimonName))
        {
            HistoricEvolutions.Add(digimonIcon.DigimonName);
        }

        OnPropertyChanged(nameof(HistoricEvolutions));
    }

    private void OnGameVariantChanged()
    {
        ChampionStageIcons = CreateIcons(EvolutionStage.Champion);
        UltimateStageIcons = CreateIcons(EvolutionStage.Ultimate);
    }

    private static ObservableCollection<DigimonIcon> CreateIcons(EvolutionStage stage) =>
        DigimonIconFactory.Create(DigimonDisplayOrder.Get(UserConfigurationManager.EvolutionCalculatorConfig.GameVariant, stage));

    private void SyncHistoricEvolutions(DigimonName[] digimonNames)
    {
        foreach (DigimonName freshStageDigimonName in digimonNames)
        {
            if (ServiceRelay.LiveMemoryReader.HistoricEvolutions.IsHistoricEvolution(freshStageDigimonName))
            {
                if (!HistoricEvolutions.Contains(freshStageDigimonName))
                {
                    HistoricEvolutions.Add(freshStageDigimonName);
                }
            }
            else
            {
                HistoricEvolutions.Remove(freshStageDigimonName);
            }
        }

        OnPropertyChanged(nameof(HistoricEvolutions));
    }

    public void Dispose() => _disposables?.Dispose();
}