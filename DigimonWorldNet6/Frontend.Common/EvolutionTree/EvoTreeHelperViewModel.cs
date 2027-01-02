using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.Interfaces.EvolutionCriteria;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Enums;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using Domain;
using Shared.Enums;
using Shared.Extensions;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Common.EvolutionTree;

public class EvoTreeHelperViewModel : BaseViewModel, INarratedPage, IDisposable
{
    private readonly CompositeDisposable _disposables;
    private readonly SpeakingSimulator _speakingSimulator;

    private SpeechDelay _speechDelay;

    public EvoTreeHelperViewModel()
    {
        SynchronizationContext uiSynchronizationContext = SynchronizationContext.Current!;

        _speakingSimulator = new SpeakingSimulator();

        InstantDisplayCommand = new CommandHandler(InstantDisplay);
        RepeatIntroductionCommand = new CommandHandler(SpeakAgain);

        _disposables = new CompositeDisposable(
            _speakingSimulator,
            UserDigimonEventHub.ProfileStatsSynchronizedObservable
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => OnProfileStatsSynced()),
            UserDigimonEventHub.ParameterStatsSynchronizedObservable
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => OnParameterStatsSynchronized()),
            UserDigimonEventHub.ConditionStatsSynchronizedObservable
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => OnConditionStatsSynchronized()),
            UserConfigurationManager.CurrentEvolutionCalculatorConfig
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(_ => BuildGraph()),
            UserConfigurationManager.CurrentSpeakingSimulatorConfig
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(config => _speechDelay = config.NarratorMode == NarratorMode.Instant ? SpeechDelay.None : SpeechDelay.Short),
            EmulatorLinkEventHub.EmulatorConnectedObservable
                .ObserveOn(uiSynchronizationContext)
                .Subscribe(OnEmulatorConnectedChanged));

        _speechDelay = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode == NarratorMode.Instant ? SpeechDelay.None : SpeechDelay.Short;

        SpeakGabumonTextAsync(GabumonEvoTreeHelperNarratorText.EMULATOR_NOT_CONNECTED_TEXT, _speechDelay).ConfigureAwait(false);

        CurrentDigimon = DigimonName.Gabumon;

        CurrentHp = "0";
        CurrentMp = "0";
        CurrentOff = "0";
        CurrentDef = "0";
        CurrentSpeed = "0";
        CurrentBrains = "0";
        CurrentWeight = "0";
        CurrentCareMistakes = "0";
        CurrentHappiness = "0";
        CurrentDiscipline = "0";
        CurrentBattles = "0";
        CurrentTechniqueCount = "0";
    }

    public double CanvasWidth => EvolutionTreeLayout.WIDTH;
    public double CanvasHeight => EvolutionTreeLayout.HEIGHT;

    public ICommand InstantDisplayCommand { get; }

    public ICommand RepeatIntroductionCommand { get; }

    public IReadOnlyList<EvoTreeNode> Nodes
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public IReadOnlyList<EvolutionTreeConnection> Connections
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public ObservableCollection<SpecialEvolutionInfo> SpecialEvolutions
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    public string GabumonText
    {
        get;
        set => SetField(ref field, value);
    } = string.Empty;

    public DigimonName CurrentDigimon
    {
        get;
        private set
        {
            if (SetField(ref field, value))
            {
                BuildGraph();
            }
        }
    }

    public CriteriaColumnViewModel? Evolution1
    {
        get;
        private set => SetField(ref field, value);
    }

    public CriteriaColumnViewModel? Evolution2
    {
        get;
        private set => SetField(ref field, value);
    }

    public CriteriaColumnViewModel? Evolution3
    {
        get;
        private set => SetField(ref field, value);
    }

    public CriteriaColumnViewModel? Evolution4
    {
        get;
        private set => SetField(ref field, value);
    }

    public CriteriaColumnViewModel? Evolution5
    {
        get;
        private set => SetField(ref field, value);
    }

    public CriteriaColumnViewModel? Evolution6
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentIconPath
    {
        get;
        private set => SetField(ref field, value);
    } = "";

    public string CurrentDigimonName
    {
        get;
        private set => SetField(ref field, value);
    } = "";

    public string CurrentHp
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentMp
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentOff
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentDef
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentSpeed
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentBrains
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentWeight
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentCareMistakes
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentHappiness
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentDiscipline
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentBattles
    {
        get;
        private set => SetField(ref field, value);
    }

    public string CurrentTechniqueCount
    {
        get;
        private set => SetField(ref field, value);
    }

    private void InstantDisplay() => _speakingSimulator.RequestInstantDisplay();

    private void OnProfileStatsSynced()
    {
        try
        {
            UserDigimon userDigimon = UserDigimon.Instance;

            // In a new game the player has no partner yet, so there is no tree to show.
            if (userDigimon.DigimonName == DigimonName.None)
            {
                return;
            }

            CurrentDigimon = userDigimon.DigimonName;
            CurrentWeight = userDigimon.Weight.ToString();

            RefreshCriteria();
        }
        catch
        {
            // Emulator may not be connected or data not available yet
        }
    }

    private void OnParameterStatsSynchronized()
    {
        try
        {
            UserDigimon d = Session.UserDigimon;
            CurrentHp = d.Hp.ToString();
            CurrentMp = d.Mp.ToString();
            CurrentOff = d.Off.ToString();
            CurrentDef = d.Def.ToString();
            CurrentSpeed = d.Speed.ToString();
            CurrentBrains = d.Brains.ToString();
        }
        catch
        {
            // Emulator may not be connected
        }

        RefreshCriteria();
    }

    private void OnConditionStatsSynchronized()
    {
        try
        {
            UserDigimon d = Session.UserDigimon;
            CurrentCareMistakes = d.CareMistakes.ToString();
            CurrentHappiness = d.Happiness.ToString();
            CurrentDiscipline = d.Discipline.ToString();
            CurrentBattles = d.Battles.ToString();
            CurrentTechniqueCount = d.TechniqueCount.ToString();
        }
        catch
        {
            // Emulator may not be connected
        }

        RefreshCriteria();
    }

    private void OnEmulatorConnectedChanged(bool isConnected)
    {
        if (isConnected)
        {
            SpeakGabumonTextAsync(GabumonEvoTreeHelperNarratorText.EMULATOR_CONNECTED_TEXT, _speechDelay).ConfigureAwait(false);
        }
        else
        {
            SpeakGabumonTextAsync(GabumonEvoTreeHelperNarratorText.EMULATOR_NOT_CONNECTED_TEXT, _speechDelay).ConfigureAwait(false);

            CurrentDigimon = DigimonName.Gabumon;

            CurrentHp = "0";
            CurrentMp = "0";
            CurrentOff = "0";
            CurrentDef = "0";
            CurrentSpeed = "0";
            CurrentBrains = "0";
            CurrentWeight = "0";
            CurrentCareMistakes = "0";
            CurrentHappiness = "0";
            CurrentDiscipline = "0";
            CurrentBattles = "0";
            CurrentTechniqueCount = "0";
        }

        // The connected game brings its own evolutions, which lead over the stored ones.
        BuildGraph();
    }

    private void RefreshCriteria()
    {
        UserDigimon userDigimon = Session.UserDigimon;
        int userHp = userDigimon.Hp, userMp = userDigimon.Mp, userOff = userDigimon.Off, userDef = userDigimon.Def;
        int userSpeed = userDigimon.Speed, userBrains = userDigimon.Brains, userWeight = userDigimon.Weight;
        int userCareMistakes = userDigimon.CareMistakes, userHappiness = userDigimon.Happiness;
        int userDiscipline = userDigimon.Discipline, userBattles = userDigimon.Battles, userTechniqueCount = userDigimon.TechniqueCount;

        List<CriteriaColumnViewModel> evolutionCriteriaDisplayViewModels = [];
        foreach (IEvolutionCriteria criteria in EvolutionPathProvider.GetEvolutionCriteria(CurrentDigimon))
        {
            DigimonName evolutionCandidate = criteria.EvolutionResult.ToDigimonType();

            CriteriaColumnViewModel criteriaColumnViewModel = new(userDigimon.DigimonName, evolutionCandidate.ToString(), DigimonIconFactory.Create(evolutionCandidate).IconPath, criteria, userHp, userMp, userOff, userDef,
                userSpeed, userBrains, userWeight, userCareMistakes, userHappiness, userDiscipline, userBattles, userTechniqueCount);

            evolutionCriteriaDisplayViewModels.Add(criteriaColumnViewModel);
        }

        if (evolutionCriteriaDisplayViewModels.Count > 0 && userDigimon.DigimonName == CurrentDigimon)
        {
            EvolutionResult evolutionResult = ServiceRelay.CalculateEvolutionResult(new EvolutionCalculationInput(userDigimon));

            foreach (CriteriaColumnViewModel column in evolutionCriteriaDisplayViewModels)
            {
                column.IsWinningEvolution = column.Criteria.EvolutionResult == evolutionResult;
            }
        }

        Evolution1 = evolutionCriteriaDisplayViewModels.Count > 0 ? evolutionCriteriaDisplayViewModels[0] : null;
        Evolution2 = evolutionCriteriaDisplayViewModels.Count > 1 ? evolutionCriteriaDisplayViewModels[1] : null;
        Evolution3 = evolutionCriteriaDisplayViewModels.Count > 2 ? evolutionCriteriaDisplayViewModels[2] : null;
        Evolution4 = evolutionCriteriaDisplayViewModels.Count > 3 ? evolutionCriteriaDisplayViewModels[3] : null;
        Evolution5 = evolutionCriteriaDisplayViewModels.Count > 4 ? evolutionCriteriaDisplayViewModels[4] : null;
        Evolution6 = evolutionCriteriaDisplayViewModels.Count > 5 ? evolutionCriteriaDisplayViewModels[5] : null;
    }

    private Task SpeakGabumonTextAsync(string text, SpeechDelay delayMs = SpeechDelay.None) => _speakingSimulator.SpeakAsync(text, output => GabumonText = output, delayMs);

    private void BuildGraph()
    {
        DigimonName currentDigimon = CurrentDigimon;

        CurrentIconPath = DigimonIconFactory.Create(currentDigimon).IconPath;
        CurrentDigimonName = currentDigimon.ToString();

        EvolutionTreeLayout layout = EvolutionTreeLayout.Create(
            currentDigimon,
            EvolutionPathProvider.GetEvolutionCriteria(currentDigimon).Select(criteria => criteria.EvolutionResult.ToDigimonType()).ToList());

        RefreshCriteria();

        Connections = layout.Connections;
        Nodes = layout.Nodes.Select(node => new EvoTreeNode(node.X, node.Y, DigimonIconFactory.Create(node.Digimon).IconPath, node.Digimon)).ToList();
        SpecialEvolutions = new ObservableCollection<SpecialEvolutionInfo>(SpecialEvolutionProvider.GetAvailableSpecialEvolutions(currentDigimon));
    }

    public void SpeakAgain() => _speakingSimulator.SpeakAgain();

    public void Dispose() => _disposables.Dispose();
}