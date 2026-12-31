using System.Reflection;
using System.Windows.Threading;
using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using Domain;
using NUnit.Framework;
using Shared;
using Shared.Constants;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.EvoTreeHelper;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class EvoTreeHelperViewModelTests
{
    private const int RANDOM_STAT_SETS_PER_DIGIMON = 15;

    private SynchronizationContext? _originalContext;
    private EvoTreeHelperViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _originalContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        Session.HistoricEvolutions.Clear();

        _sut = new EvoTreeHelperViewModel();
        ProcessUiQueue();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        Session.HistoricEvolutions.Clear();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        SynchronizationContext.SetSynchronizationContext(_originalContext);
    }

    /// <summary>A new game is connected before the player has a partner.</summary>
    [Test]
    public void Tree_ShouldKeepItsDigimon_WhenThereIsNoPartnerYet()
    {
        // Arrange
        FieldInfo name = typeof(UserDigimon).GetField("<DigimonName>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!;
        object? original = name.GetValue(UserDigimon.Instance);
        name.SetValue(UserDigimon.Instance, DigimonName.None);

        try
        {
            // Act
            UserDigimonEventHub.SignalProfileStatsSynchronized();
            ProcessUiQueue();
            UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
            Action act = ProcessUiQueue;

            // Assert
            act.ShouldNotThrow();
            _sut.CurrentDigimon.ShouldBe(DigimonName.Gabumon);
            _sut.Nodes.ShouldNotBeEmpty();
        }
        finally
        {
            name.SetValue(UserDigimon.Instance, original);
        }
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void WinningEvolution_ShouldMatchCalculator_ForEveryDigimonWithRandomStatsAndHistory(GameVariant variant)
    {
        // Arrange
        Random random = new(1);
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);
        ProcessUiQueue();
        DigimonName[] available = DigimonTypes.Get(variant).ToArray();

        foreach (DigimonName digimon in available.Where(d => EvolutionStageMapper.Get(d) != EvolutionStage.Ultimate))
        {
            int maxStat = EvolutionStageMapper.Get(digimon) == EvolutionStage.Champion ? 999 : 250;

            for (int i = 0; i < RANDOM_STAT_SETS_PER_DIGIMON; i++)
            {
                Session.HistoricEvolutions.Clear();
                foreach (DigimonName historic in available.Where(_ => random.Next(2) == 0))
                {
                    Session.HistoricEvolutions.Add(historic);
                }

                // Act
                Session.UserDigimon.Set(digimon, random.Next(maxStat) * 10, random.Next(maxStat) * 10, random.Next(maxStat), random.Next(maxStat), random.Next(maxStat), random.Next(maxStat),
                    random.Next(12), random.Next(5, 60), random.Next(101), random.Next(101), random.Next(60), random.Next(57));
                SynchronizeStats();

                // Assert
                EvolutionResult calculated = ServiceRelay.CalculateEvolutionResult(new EvolutionCalculationInput(Session.UserDigimon));
                EvolutionResult[] expected = Columns().Any(column => column.Criteria.EvolutionResult == calculated) ? [calculated] : [];
                Columns().Where(column => column.IsWinningEvolution).Select(column => column.Criteria.EvolutionResult).ShouldBe(expected, $"{digimon} in {variant}, calculated {calculated}");

                if (expected.Length == 0)
                {
                    calculated.ShouldBeOneOf(EvolutionResult.None, EvolutionResult.Numemon);
                }
            }
        }
    }

    [Test]
    public void Columns_ShouldFollowGameVariant_WhenVariantIsSwitched()
    {
        // Arrange
        Session.UserDigimon.Set(DigimonName.Greymon, 10, 10, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0);
        SynchronizeStats();
        Columns().ShouldNotContain(column => column.Criteria.EvolutionResult == EvolutionResult.Gigadramon);

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
        ProcessUiQueue();

        // Assert
        Columns().ShouldContain(column => column.Criteria.EvolutionResult == EvolutionResult.Gigadramon);
    }

    private static void SynchronizeStats()
    {
        UserDigimonEventHub.SignalProfileStatsSynchronized();
        ProcessUiQueue();
        UserDigimonEventHub.SignalParameterStatsSynchronized();
        ProcessUiQueue();
    }

    private List<CriteriaColumnViewModel> Columns() =>
        new[] { _sut.Evolution1, _sut.Evolution2, _sut.Evolution3, _sut.Evolution4, _sut.Evolution5, _sut.Evolution6 }.OfType<CriteriaColumnViewModel>().ToList();

    private static void ProcessUiQueue() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    [Test]
    public void Stats_ShouldFollowTheDigimon_AndBeZeroWithoutAConnection()
    {
        // Arrange
        Session.UserDigimon.Set(DigimonName.Agumon, 10, 20, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12);

        // Act
        SynchronizeStats();
        UserDigimonEventHub.SignalConditionStatsSynchronized();
        ProcessUiQueue();

        // Assert
        _sut.CurrentDigimon.ShouldBe(DigimonName.Agumon);
        GetStats().ShouldBe(["10", "20", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"]);

        // Act & Assert
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        ProcessUiQueue();
        _sut.CurrentDigimon.ShouldBe(DigimonName.Gabumon);
        GetStats().ShouldAllBe(stat => stat == "0");

        string[] GetStats() =>
        [
            _sut.CurrentHp, _sut.CurrentMp, _sut.CurrentOff, _sut.CurrentDef, _sut.CurrentSpeed, _sut.CurrentBrains,
            _sut.CurrentCareMistakes, _sut.CurrentWeight, _sut.CurrentHappiness, _sut.CurrentDiscipline, _sut.CurrentBattles, _sut.CurrentTechniqueCount
        ];
    }

    [Test]
    public void Page_ShouldShowGabumonWithoutStats_WhenThereIsNoConnection()
    {
        // Arrange: before it hears that there is no connection.
        using EvoTreeHelperViewModel sut = new();

        // Act & Assert
        new[]
        {
            sut.CurrentHp, sut.CurrentMp, sut.CurrentOff, sut.CurrentDef, sut.CurrentSpeed, sut.CurrentBrains, sut.CurrentWeight,
            sut.CurrentCareMistakes, sut.CurrentHappiness, sut.CurrentDiscipline, sut.CurrentBattles, sut.CurrentTechniqueCount
        }.ShouldAllBe(stat => stat == "0");
        (sut.CurrentDigimon, sut.CurrentDigimonName).ShouldBe((DigimonName.Gabumon, "Gabumon"));
        sut.Evolution1.ShouldNotBeNull();
    }
}