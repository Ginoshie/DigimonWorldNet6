using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Input;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Evolution.Calculator.Core.Training;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.Enums;
using DigimonWorld.Frontend.Common.Services;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using MemoryAccess;
using MemoryAccess.MemoryValues.Digimon;
using MemoryAccess.MemoryValues.Tamer;
using MemoryAccess.MemoryValues.World;
using Shared;
using Shared.Configuration;
using Shared.Constants;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.Common.Training;

/// <summary>
/// What the trainings of the Green Gym give. While connected everything comes from the game, otherwise the user fills it in.
/// </summary>
public sealed class TrainingViewModel : BaseViewModel, INarratedPage, IDisposable
{
    private const int TRAINING_MANUAL = 33;

    // These tell that a Digimon joined the city: 200 and its ID.
    private const int KABUTERIMON_TRIGGER = 219;
    private const int KUWAGAMON_TRIGGER = 251;

    private readonly CompositeDisposable _disposables;
    private readonly SpeakingSimulator _speakingSimulator = new();
    private readonly SynchronizationContext _uiSynchronizationContext = SynchronizationContext.Current!;

    private TrainingProfile _profile = TrainingProfiles.Get(DigimonName.Agumon);
    private EvolutionStage _stage = EvolutionStage.Rookie;
    private int _tiredness;
    private bool _isVice;
    private bool _isUpdating;
    private bool _isShowingMoves;
    private string _spokenText = string.Empty;

    // Also of moves that only other Digimon can have, because a Digimon keeps them when it evolves.
    private readonly HashSet<byte> _knownMoves = [];

    public TrainingViewModel()
    {
        Rows = TrainingRowViewModel.CreateAll(OnStationChanged, TellAboutTraining, OnGoalChanged);

        InstantDisplayCommand = new CommandHandler(_speakingSimulator.RequestInstantDisplay);
        RepeatIntroductionCommand = new CommandHandler(RepeatIntroduction);

        UpdateGameVersion(UserConfigurationManager.EvolutionCalculatorConfig);

        _disposables = new CompositeDisposable(
            UserConfigurationManager.CurrentEvolutionCalculatorConfig.Skip(1).ObserveOn(_uiSynchronizationContext).Subscribe(UpdateGameVersion),
            EmulatorLinkEventHub.EmulatorConnectedObservable.ObserveOn(_uiSynchronizationContext).Subscribe(OnConnectedChanged),
            EmulatorLinkEventHub.TrainingStatsSynchronizedObservable.ObserveOn(_uiSynchronizationContext).Subscribe(_ => TrySync())
        );

        if (ServiceRelay.LiveMemoryReader.Connected)
        {
            OnConnectedChanged(true);
        } else
        {
            SpeakForNow();
        }
    }

    public IReadOnlyList<TrainingRowViewModel> Rows { get; }

    public ICommand InstantDisplayCommand { get; }

    /// <summary>When the user clicks Kabuterimon, so they can always read what to do.</summary>
    public ICommand RepeatIntroductionCommand { get; }

    /// <summary>What Kabuterimon has said so far. Only the desktop app has room for him.</summary>
    public string KabuterimonText
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public IReadOnlyList<FoodBoost> Foods => FoodBoost.All;

    public IReadOnlyList<DigimonName> AvailableDigimon
    {
        get;
        private set => SetField(ref field, value);
    } = [];

    /// <summary>Whether the user fills in the page, because there is no connection.</summary>
    public bool CanEdit
    {
        get;
        set => SetField(ref field, value);
    } = true;

    public DigimonName SelectedDigimon
    {
        get;
        set
        {
            if (!SetField(ref field, value))
            {
                return;
            }

            // What Kabuterimon told about a training was for the other Digimon.
            SpeakForNow();

            if (!_isUpdating)
            {
                _profile = TrainingProfiles.Get(value);
                _stage = EvolutionStageMapper.Get(value);
                Update();
            }
        }
    } = DigimonName.Agumon;

    public bool KabuterimonIsRecruited
    {
        get;
        set => SetUpgrade(ref field, value, KabuterimonTrainingNarratorText.KABUTERIMON_TEXT, nameof(KabuterimonIsRecruited));
    }

    public bool KuwagamonIsRecruited
    {
        get;
        set => SetUpgrade(ref field, value, KabuterimonTrainingNarratorText.KUWAGAMON_TEXT, nameof(KuwagamonIsRecruited));
    }

    public bool HasTrainingManual
    {
        get;
        set => SetUpgrade(ref field, value, KabuterimonTrainingNarratorText.MANUAL_TEXT, nameof(HasTrainingManual));
    }

    public FoodBoost SelectedFood
    {
        get;
        set
        {
            // A list makes it null for a moment, or when a mod has a food that is not in it.
            if (value != null)
            {
                SetAndUpdate(ref field, value, nameof(SelectedFood));
            }
        }
    } = FoodBoost.None;

    /// <summary>With the number from which the Digimon is tired.</summary>
    public string Tiredness
    {
        get;
        set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>The Digimon in the game is so tired that its next training can cost extra happiness and discipline.</summary>
    public bool NextTrainingCanCostExtra
    {
        get;
        private set
        {
            if (SetField(ref field, value))
            {
                SpeakForNow();
            }
        }
    }

    public string Energy
    {
        get;
        set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(EnergyWithCost));
        }
    } = MoveLearning.UNKNOWN;

    public int EnergyCost
    {
        get;
        set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(EnergyWithCost));
        }
    }

    public string EnergyWithCost => Energy == MoveLearning.UNKNOWN ? $"{EnergyCost} per training" : $"{Energy} ({EnergyCost} per training)";

    /// <summary>"None" when there is nothing left to learn, or Brains is at the maximum.</summary>
    public string NextMove
    {
        get;
        set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(NextMoveWithChance));
        }
    } = MoveLearning.UNKNOWN;

    public string MoveChance
    {
        get;
        set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(NextMoveWithChance));
        }
    } = MoveLearning.UNKNOWN;

    public string NextMoveWithChance => new MoveLearning(NextMove, MoveChance, MoveBrains).MoveWithChance;

    /// <summary>The Brains that the Digimon has, and how high it must be for the next chance, with the trainings that takes.</summary>
    public string MoveBrains
    {
        get;
        set => SetField(ref field, value);
    } = MoveLearning.UNKNOWN;

    /// <summary>The moves the Digimon can learn from training its brains. Empty for a Fresh or In-Training.</summary>
    public IReadOnlyList<KnownMoveViewModel> KnownMoves
    {
        get;
        private set
        {
            SetField(ref field, value);
            OnPropertyChanged(nameof(KnownMovesInColumns));
            OnPropertyChanged(nameof(HasMoves));
        }
    } = [];

    /// <summary>The same moves for a grid of two columns, which is filled from left to right, so they are in order from top to bottom.</summary>
    public IReadOnlyList<KnownMoveViewModel> KnownMovesInColumns
    {
        get
        {
            int rows = (KnownMoves.Count + 1) / 2;

            return KnownMoves.Take(rows).SelectMany((move, row) => KnownMoves.Skip(rows + row).Take(1).Prepend(move)).ToList();
        }
    }

    public bool HasMoves => KnownMoves.Count > 0;

    public string KnownMoveCount
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public IReadOnlyList<FoodEnergy> EnergyFoods => FoodEnergy.All;

    /// <summary>The food the user gives for the energy of all trainings.</summary>
    public FoodEnergy SelectedEnergyFood
    {
        get;
        set
        {
            // A list makes it null for a moment.
            if (value != null && SetField(ref field, value))
            {
                UpdatePlan();
            }
        }
    } = FoodEnergy.All[0];

    public string PlanTrainings
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public string PlanTime
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public string PlanEnergy
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    public string PlanTiredness
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    /// <summary>How many of the selected food give that energy.</summary>
    public string PlanFood
    {
        get;
        private set => SetField(ref field, value);
    } = string.Empty;

    private void OnConnectedChanged(bool isConnected)
    {
        CanEdit = !isConnected;
        SpeakForNow();

        if (isConnected)
        {
            TrySync();
        } else
        {
            _tiredness = 0;
            Energy = MoveLearning.UNKNOWN;

            foreach (TrainingRowViewModel row in Rows)
            {
                row.ShowProgress(row.IsUpgraded ? TrainingCalculator.TRAININGS_FOR_UPGRADE : 0);
            }

            Update();
        }
    }

    private void SpeakForNow() => Speak(NextTrainingCanCostExtra ? KabuterimonTrainingNarratorText.GetTirednessWarning(TrainingCalculator.GetPenaltyTiredness(_isVice)) : KabuterimonTrainingNarratorText.INTRO_TEXT);

    private void TellAboutTraining(TrainingRowViewModel row)
    {
        if (row.IsGood || row.IsBad)
        {
            Speak(row.NarratorText);
        }
    }

    private void Speak(string text)
    {
        if (text != _spokenText)
        {
            _spokenText = text;
            _ = _speakingSimulator.SpeakAsync(text, output => KabuterimonText = output, SpeechDelay.Short);
        }
    }

    private void TrySync()
    {
        try
        {
            Sync(ServiceRelay.LiveMemoryReader);
        }
        catch (Exception exception)
        {
            // The game can load another save while it is read. The next time it is complete.
            Debug.WriteLine($"Error syncing the trainings: {exception}");
        }
    }

    private void Sync(LiveMemoryReader reader)
    {
        TrainingStats stats = reader.TrainingStats;

        // A new game connects before there is a partner.
        if (!reader.Connected || stats.Digimon == 0)
        {
            return;
        }

        _isUpdating = true;

        try
        {
            SelectedDigimon = DigimonTypes.Get(stats.Digimon, UserConfigurationManager.EvolutionCalculatorConfig.GameVariant).DigimonName;
            _profile = new TrainingProfile(stats.TrainingType, stats.EnergyCapacity, stats.EnergyUsage);
            _stage = (EvolutionStage)(Math.Clamp(stats.Level, 1, 5) - 1);
            _tiredness = reader.ConditionStats.Tiredness;

            KabuterimonIsRecruited = reader.GameProgress.Progress.IsTriggerSet(KABUTERIMON_TRIGGER);
            KuwagamonIsRecruited = reader.GameProgress.Progress.IsTriggerSet(KUWAGAMON_TRIGGER);
            HasTrainingManual = Enumerable.Range(0, InventoryStats.SLOT_COUNT).Any(slot => reader.InventoryStats.GetItemType(slot) == TRAINING_MANUAL && reader.InventoryStats.GetItemAmount(slot) > 0);

            StatBoosts boosts = (StatBoosts)stats.BoostFlags;
            SelectedFood = boosts == StatBoosts.None
                ? FoodBoost.None
                : FoodBoost.All.FirstOrDefault(food => food.Stats == boosts && food.Value == stats.BoostValue) ?? new FoodBoost("Other food", boosts, stats.BoostValue);

            ParameterStats parameters = reader.ParameterStats;
            StatGains current = new(parameters.Hp, parameters.Mp, parameters.Offense, parameters.Defense, parameters.Speed, parameters.Brains);

            foreach (TrainingRowViewModel row in Rows)
            {
                row.Current = current.Get(row.Station);
                int counter = stats.StationCounters[(int)GetUpgradedStation(row.Station)];
                row.IsUpgraded = counter >= TrainingCalculator.TRAININGS_FOR_UPGRADE;
                row.ShowProgress(counter);
            }
        }
        finally
        {
            _isUpdating = false;
        }

        Energy = $"{reader.CareStats.EnergyLevel}/{_profile.EnergyCapacity}";
        ReadKnownMoves(reader.GameProgress.Progress.Partner);
        Update();
        ShowNextMove(reader.GameProgress.TrainingMove, reader.ParameterStats.Brains);
    }

    private void ReadKnownMoves(Partner? partner)
    {
        if (partner != null)
        {
            _knownMoves.Clear();
            _knownMoves.UnionWith(TrainingMoves.All.Where(move => partner.Knows(move)));
        }
    }

    private void ShowNextMove(TrainingMove? move, int brains)
    {
        MoveLearning learning = MoveLearning.Create(move, brains, TrainingCalculator.Calculate(TrainingStation.Brains, CreateInput()).Gains.Brains);

        (NextMove, MoveChance, MoveBrains) = (learning.Move, learning.Chance, learning.Brains);
    }

    private void UpdateMoves()
    {
        if (!KnownMoves.Select(move => move.Move).SequenceEqual(TrainingMoves.Get(SelectedDigimon, _isVice)))
        {
            KnownMoves = KnownMoveViewModel.CreateAll(SelectedDigimon, _isVice, OnKnownMovesChanged);
        }

        _isShowingMoves = true;

        foreach (KnownMoveViewModel move in KnownMoves)
        {
            move.IsKnown = _knownMoves.Contains(move.Move);
        }

        _isShowingMoves = false;
        KnownMoveCount = HasMoves ? $"{KnownMoves.Count(move => move.IsKnown)}/{KnownMoves.Count}" : MoveLearning.NO_MOVE;

        // While connected, the game tells the next move, also for a mod with other moves.
        if (CanEdit)
        {
            ShowNextMove(TrainingMoves.FindNext(SelectedDigimon, _isVice, _knownMoves), Rows[(int)TrainingStation.Brains].Current);
        }
    }

    private void OnKnownMovesChanged()
    {
        if (_isShowingMoves)
        {
            return;
        }

        foreach (KnownMoveViewModel move in KnownMoves)
        {
            if (move.IsKnown)
            {
                _knownMoves.Add(move.Move);
            } else
            {
                _knownMoves.Remove(move.Move);
            }
        }

        UpdateMoves();
    }

    private void UpdateGameVersion(EvolutionCalculatorConfig config)
    {
        _isVice = config.GameVariant.HasFlag(GameVariant.Vice);
        AvailableDigimon = DigimonTypes.Get(config.GameVariant).ToList();

        if (!AvailableDigimon.Contains(SelectedDigimon))
        {
            SelectedDigimon = AvailableDigimon[0];
        }

        // The stations of MP and Brains are only together in the US version.
        _isUpdating = true;
        Rows[(int)TrainingStation.Brains].IsUpgraded = Rows[(int)GetUpgradedStation(TrainingStation.Brains)].IsUpgraded;
        _isUpdating = false;
        Update();
    }

    private TrainingStation GetUpgradedStation(TrainingStation station) => TrainingCalculator.GetUpgradedStation(station, _isVice);

    private void OnStationChanged(TrainingRowViewModel changed)
    {
        foreach (TrainingRowViewModel row in Rows.Where(row => GetUpgradedStation(row.Station) == GetUpgradedStation(changed.Station)))
        {
            row.IsUpgraded = changed.IsUpgraded;
        }

        if (!_isUpdating)
        {
            Update();
            TellAboutUpgrade(changed.IsUpgraded, KabuterimonTrainingNarratorText.UPGRADED_TEXT);
        }
    }

    private void SetUpgrade(ref bool field, bool value, string explanation, string name)
    {
        if (SetField(ref field, value, name) && !_isUpdating)
        {
            Update();
            TellAboutUpgrade(value, explanation);
        }
    }

    private void TellAboutUpgrade(bool isTicked, string explanation)
    {
        if (isTicked)
        {
            Speak(explanation);
        } else
        {
            SpeakForNow();
        }
    }

    private void SetAndUpdate<T>(ref T field, T value, string name)
    {
        if (SetField(ref field, value, name) && !_isUpdating)
        {
            Update();
        }
    }

    private TrainingInput CreateInput() =>
        new(_profile, _stage, KabuterimonIsRecruited, KuwagamonIsRecruited, Rows.Where(row => row.IsUpgraded).Select(row => row.Station).ToHashSet(), HasTrainingManual, SelectedFood, _tiredness, _isVice);

    private void Update()
    {
        TrainingInput input = CreateInput();

        foreach (TrainingRowViewModel row in Rows)
        {
            row.Show(TrainingCalculator.Calculate(row.Station, input));
        }

        int limit = TrainingCalculator.GetPenaltyTiredness(_isVice);
        Tiredness = CanEdit
            ? $"Tired at {limit}"
            : _tiredness >= limit
                ? $"{_tiredness} (tired)"
                : $"{_tiredness} (tired at {limit})";
        NextTrainingCanCostExtra = !CanEdit && TrainingCalculator.NextCanCostExtra(_tiredness, _isVice);
        EnergyCost = _profile.EnergyUsage + TrainingCalculator.EXTRA_ENERGY;
        UpdatePlan();
        UpdateMoves();
    }

    private void OnGoalChanged()
    {
        if (!_isUpdating)
        {
            UpdatePlan();
            UpdateMoves();
        }
    }

    private void UpdatePlan()
    {
        IReadOnlyDictionary<TrainingStation, int> plan = TrainingPlanner.Plan(Rows.ToDictionary(row => row.Station, row => row.Goal - row.Current), CreateInput());

        foreach (TrainingRowViewModel row in Rows)
        {
            row.Trainings = plan[row.Station];
        }

        TrainingTotals totals = TrainingTotals.Create(plan, EnergyCost, SelectedEnergyFood, _isVice);
        PlanTrainings = totals.Trainings;
        PlanTime = totals.Time;
        PlanEnergy = totals.Energy;
        PlanTiredness = totals.Tiredness;
        PlanFood = totals.Food;
    }

    /// <summary>Starts with the introduction or the warning again, also when he told about a training before.</summary>
    public void SpeakAgain()
    {
        Silence();
        SpeakForNow();
    }

    private void RepeatIntroduction()
    {
        Silence();
        Speak(KabuterimonTrainingNarratorText.INTRO_TEXT);
    }

    private void Silence() => _spokenText = KabuterimonText = string.Empty;

    public void Dispose()
    {
        _disposables.Dispose();
        _speakingSimulator.Dispose();
    }
}