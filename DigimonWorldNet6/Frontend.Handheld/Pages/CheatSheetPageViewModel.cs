using System;
using System.Collections.Generic;
using System.Linq;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Inputs;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>Everything of the cheat sheet in groups, one section at a time.</summary>
public sealed class CheatSheetPageViewModel : BaseViewModel, IDisposable
{
    private static readonly string[] _evolutionStats = ["Max HP", "Max MP", "Offense", "Defense", "Speed", "Brains", "Weight", "Care mistakes", "Happiness", "Discipline", "Battles", "Evo age (h)"];

    private IReadOnlyList<InputGroup> _groups;

    public CheatSheetPageViewModel()
    {
        IReadOnlyList<InputGroup> digimon = CreateDigimon();
        _groups = digimon;

        Sections = new (string Name, Func<IReadOnlyList<InputGroup>> Create)[]
        {
            ("Digimon", () => digimon), ("Evolution", () => CreateEvolution(digimon)), ("Moves", CreateMoves), ("Recruits", CreateRecruits), ("Tamer", CreateTamer), ("Technical", CreateTechnical), ("Combat", CreateCombat)
        }.Select(section => CreateSection(section.Name, new Lazy<IReadOnlyList<InputGroup>>(section.Create))).ToList();

        Sections[0].SelectCommand.Execute(null);
    }

    public CheatSheetViewModel Cheats { get; } = new();

    public IReadOnlyList<Choice> Sections { get; }

    public IReadOnlyList<InputGroup> Groups
    {
        get => _groups;
        private set => SetField(ref _groups, value);
    }

    public void Dispose() => Cheats.Dispose();

    private Choice CreateSection(string name, Lazy<IReadOnlyList<InputGroup>> groups) => new(name, () => groups.IsValueCreated && groups.Value == Groups, () =>
    {
        Groups = groups.Value;

        foreach (Choice section in Sections)
        {
            section.Refresh();
        }
    });

    private IReadOnlyList<InputGroup> CreateDigimon() =>
    [
        new InputGroup("Presets",
        [
            new ActionsInput([new ActionButton("Max stats", Cheats.MaxStatsCommand), new ActionButton("Heal", Cheats.HealCommand), new ActionButton("Max happiness", Cheats.MaxHappinessCommand), new ActionButton("Max discipline", Cheats.MaxDisciplineCommand)]),
            new ActionsInput([new ActionButton("Feed", Cheats.FeedCommand), new ActionButton("Full energy", Cheats.FullEnergyCommand), new ActionButton("Clear virus", Cheats.ClearVirusCommand), new ActionButton("Clear mistakes", Cheats.CleanSlateCommand)]),
            new ActionsInput([new ActionButton("Max lives", Cheats.MaxLivesCommand), new ActionButton("Age 0", Cheats.NewbornCommand), new ActionButton("Min lifespan", Cheats.MinLifespanCommand), new ActionButton("Max lifespan", Cheats.MaxLifespanCommand)])
        ]),
        new InputGroup("Stats",
        [
            new NumberInput("HP", CheatSheetInputInfo.CurrentHpTooltip, CheatSheetInputInfo.CURRENT_HP_MIN, CheatSheetInputInfo.CURRENT_HP_MAX, Cheats.StatCurrentHp),
            new NumberInput("Max HP", CheatSheetInputInfo.HpTooltip, CheatSheetInputInfo.HP_MIN, CheatSheetInputInfo.HP_MAX, Cheats.StatHp),
            new NumberInput("MP", CheatSheetInputInfo.CurrentMpTooltip, CheatSheetInputInfo.CURRENT_MP_MIN, CheatSheetInputInfo.CURRENT_MP_MAX, Cheats.StatCurrentMp),
            new NumberInput("Max MP", CheatSheetInputInfo.MpTooltip, CheatSheetInputInfo.MP_MIN, CheatSheetInputInfo.MP_MAX, Cheats.StatMp),
            new NumberInput("Offense", CheatSheetInputInfo.OffenseTooltip, CheatSheetInputInfo.OFFENSE_MIN, CheatSheetInputInfo.OFFENSE_MAX, Cheats.StatOffense),
            new NumberInput("Defense", CheatSheetInputInfo.DefenseTooltip, CheatSheetInputInfo.DEFENSE_MIN, CheatSheetInputInfo.DEFENSE_MAX, Cheats.StatDefense),
            new NumberInput("Speed", CheatSheetInputInfo.SpeedTooltip, CheatSheetInputInfo.SPEED_MIN, CheatSheetInputInfo.SPEED_MAX, Cheats.StatSpeed),
            new NumberInput("Brains", CheatSheetInputInfo.BrainsTooltip, CheatSheetInputInfo.BRAINS_MIN, CheatSheetInputInfo.BRAINS_MAX, Cheats.StatBrains)
        ]),
        new InputGroup("Care",
        [
            new NumberInput("Tiredness", CheatSheetInputInfo.ConditionTirednessTooltip, CheatSheetInputInfo.CONDITION_TIREDNESS_MIN, CheatSheetInputInfo.CONDITION_TIREDNESS_MAX, Cheats.ConditionTiredness),
            new NumberInput("Happiness", CheatSheetInputInfo.HappinessTooltip, CheatSheetInputInfo.HAPPINESS_MIN, CheatSheetInputInfo.HAPPINESS_MAX, Cheats.ConditionHappiness),
            new NumberInput("Discipline", CheatSheetInputInfo.DisciplineTooltip, CheatSheetInputInfo.DISCIPLINE_MIN, CheatSheetInputInfo.DISCIPLINE_MAX, Cheats.ConditionDiscipline),
            new NumberInput("Care mistakes", CheatSheetInputInfo.CareMistakesTooltip, CheatSheetInputInfo.CARE_MISTAKES_MIN, CheatSheetInputInfo.CARE_MISTAKES_MAX, Cheats.ConditionCareMistakes),
            new NumberInput("Battles", CheatSheetInputInfo.BattlesTooltip, CheatSheetInputInfo.BATTLES_MIN, CheatSheetInputInfo.BATTLES_MAX, Cheats.ConditionBattles),
            new NumberInput("Poop level", CheatSheetInputInfo.PoopLevelTooltip, CheatSheetInputInfo.POOP_LEVEL_MIN, CheatSheetInputInfo.POOP_LEVEL_MAX, Cheats.CarePoopLevel),
            new NumberInput("Pooping timer", CheatSheetInputInfo.PoopingTimerTooltip, CheatSheetInputInfo.POOPING_TIMER_MIN, CheatSheetInputInfo.POOPING_TIMER_MAX, Cheats.CarePoopingTimer),
            new NumberInput("Energy level", CheatSheetInputInfo.EnergyLevelTooltip, CheatSheetInputInfo.ENERGY_LEVEL_MIN, CheatSheetInputInfo.ENERGY_LEVEL_MAX, Cheats.CareEnergyLevel),
            new NumberInput("Hungry timer", CheatSheetInputInfo.HungryTimerTooltip, CheatSheetInputInfo.HUNGRY_TIMER_MIN, CheatSheetInputInfo.HUNGRY_TIMER_MAX, Cheats.CareHungryTimer),
            new NumberInput("Starvation timer", CheatSheetInputInfo.StarvationTimerTooltip, CheatSheetInputInfo.STARVATION_TIMER_MIN, CheatSheetInputInfo.STARVATION_TIMER_MAX, Cheats.CareStarvationTimer),
            new NumberInput("Lifespan (h)", CheatSheetInputInfo.LifespanTooltip, CheatSheetInputInfo.LIFESPAN_MIN, CheatSheetInputInfo.LIFESPAN_MAX, Cheats.CareLifespan),
            new NumberInput("Virus bar", CheatSheetInputInfo.VirusBarTooltip, CheatSheetInputInfo.VIRUS_BAR_MIN, CheatSheetInputInfo.VIRUS_BAR_MAX, Cheats.CareVirusBar)
        ]),
        new InputGroup("Profile",
        [
            new NumberInput("Weight", CheatSheetInputInfo.WeightTooltip, CheatSheetInputInfo.WEIGHT_MIN, CheatSheetInputInfo.WEIGHT_MAX, Cheats.ProfileWeight),
            new NumberInput("Lives", CheatSheetInputInfo.LivesTooltip, CheatSheetInputInfo.LIVES_MIN, CheatSheetInputInfo.LIVES_MAX, Cheats.ProfileLives),
            new NumberInput("Age (days)", CheatSheetInputInfo.AgeInDaysTooltip, CheatSheetInputInfo.AGE_IN_DAYS_MIN, CheatSheetInputInfo.AGE_IN_DAYS_MAX, Cheats.TechnicalAgeInDays),
            new NumberInput("Evo age (h)", CheatSheetInputInfo.EvolutionAgeTooltip, CheatSheetInputInfo.EVOLUTION_AGE_MIN, CheatSheetInputInfo.EVOLUTION_AGE_MAX, Cheats.TechnicalEvolutionAgeInHours)
        ]),
        new InputGroup("Condition",
        [
            .. Cheats.ConditionFlags
        ])
    ];

    /// <param name="digimon">The groups with every number of the Digimon.</param>
    private IReadOnlyList<InputGroup> CreateEvolution(IReadOnlyList<InputGroup> digimon) =>
    [
        new InputGroup("Evolution",
        [
            new ActionsInput([new ActionButton("Reset", Cheats.ResetEvolutionTimerCommand), new ActionButton("Evolve", Cheats.ReadyEvolutionTimerCommand)]),
            new ListInput("", Cheats.EvolutionTargetOptions, Cheats, () => Cheats.SelectedEvolutionTarget, option => Cheats.SelectedEvolutionTarget = (EvolutionTargetOption)option),
            new ActionsInput([new ActionButton("Weight", Cheats.IdealWeightCommand), new ActionButton("Mistakes", Cheats.IdealCareMistakesCommand)])
        ]),
        new InputGroup("Stats", _evolutionStats.Select(stat => digimon.SelectMany(group => group.Inputs).OfType<NumberInput>().Single(input => input.Label == stat)).ToList())
    ];

    private IReadOnlyList<InputGroup> CreateMoves() =>
    [
        new InputGroup("Presets", [new ActionsInput([new ActionButton("Learn all", Cheats.LearnAllTechniquesCommand), new ActionButton("Forget all", Cheats.ForgetAllTechniquesCommand)])]),
        .. Cheats.TechniqueGroups.Select(group => new InputGroup(group.Name, [new ActionsInput([new ActionButton(group, () => group.ToggleText, group.ToggleCommand)]), .. group.Techniques]))
    ];

    private IReadOnlyList<InputGroup> CreateRecruits() =>
    [
        new InputGroup("Presets", [new ActionsInput([new ActionButton("Recruit all", Cheats.RecruitAllCommand), new ActionButton("Clear all", Cheats.ClearRecruitmentsCommand)])]),
        .. Cheats.RecruitmentZonesLeft.Concat(Cheats.RecruitmentZonesRight).Select(zone => new InputGroup(zone.Name, [new ActionsInput([new ActionButton(zone, () => zone.ToggleText, zone.ToggleCommand)]), .. zone.Recruitments]))
    ];

    private IReadOnlyList<InputGroup> CreateTamer() =>
    [
        new InputGroup("Presets",
        [
            new ActionsInput([new ActionButton("Min bits", Cheats.MinBitsCommand), new ActionButton("Max bits", Cheats.MaxBitsCommand), new ActionButton("Min level", Cheats.MinTamerLevelCommand), new ActionButton("Max level", Cheats.MaxTamerLevelCommand)])
        ]),
        new InputGroup("Tamer",
        [
            new NumberInput("Bits", CheatSheetInputInfo.BitsTooltip, CheatSheetInputInfo.BITS_MIN, CheatSheetInputInfo.BITS_MAX, Cheats.TamerBits),
            new NumberInput("Merit points", CheatSheetInputInfo.MeritPointsTooltip, CheatSheetInputInfo.MERIT_POINTS_MIN, CheatSheetInputInfo.MERIT_POINTS_MAX, Cheats.TamerMeritPoints),
            new NumberInput("Level", CheatSheetInputInfo.TamerLevelTooltip, CheatSheetInputInfo.TAMER_LEVEL_MIN, CheatSheetInputInfo.TAMER_LEVEL_MAX, Cheats.TamerLevel),
            new NumberInput("Inventory size", CheatSheetInputInfo.InventorySizeTooltip, CheatSheetInputInfo.INVENTORY_SIZE_MIN, CheatSheetInputInfo.INVENTORY_SIZE_MAX, Cheats.InventorySize)
        ]),
        new InputGroup("Inventory",
        [
            .. Cheats.InventorySlots.SelectMany(CreateSlot)
        ])
    ];

    private IReadOnlyList<InputGroup> CreateTechnical() =>
    [
        new InputGroup("Time",
        [
            new NumberInput("Year", CheatSheetInputInfo.YearTooltip, CheatSheetInputInfo.YEAR_MIN, CheatSheetInputInfo.YEAR_MAX, Cheats.WorldYear),
            new NumberInput("Day", CheatSheetInputInfo.DayTooltip, CheatSheetInputInfo.DAY_MIN, CheatSheetInputInfo.DAY_MAX, Cheats.WorldDay),
            new NumberInput("Hour", CheatSheetInputInfo.HourTooltip, CheatSheetInputInfo.HOUR_MIN, CheatSheetInputInfo.HOUR_MAX, Cheats.WorldHour),
            new NumberInput("Minute", CheatSheetInputInfo.MinuteTooltip, CheatSheetInputInfo.MINUTE_MIN, CheatSheetInputInfo.MINUTE_MAX, Cheats.WorldMinute)
        ]),
        new InputGroup("RNG",
        [
            new NumberInput("RNG", CheatSheetInputInfo.RngTooltip, CheatSheetInputInfo.RNG_MIN, CheatSheetInputInfo.RNG_MAX, Cheats.TechnicalRng) { ShowsLabel = false }
        ]),
        new InputGroup("Evolution",
        [
            new ListInput("Evolve To", Cheats.EvolveTargets, Cheats, () => Cheats.SelectedEvolveTarget, option => Cheats.SelectedEvolveTarget = (EvolveTargetOption)option)
        ]),
        new InputGroup("Training",
        [
            Cheats.TechnicalUpgradeCounterHp,
            Cheats.TechnicalUpgradeCounterMp,
            Cheats.TechnicalUpgradeCounterOffense,
            Cheats.TechnicalUpgradeCounterDefense,
            Cheats.TechnicalUpgradeCounterSpeed,
            Cheats.TechnicalGoldenPoopEnabled
        ])
    ];

    private IReadOnlyList<InputGroup> CreateCombat() =>
    [
        new InputGroup("Effect timers",
        [
            new NumberInput("Poison", CheatSheetInputInfo.PoisonTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatPoisonTimer),
            new NumberInput("Confused", CheatSheetInputInfo.ConfusedTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatConfusedTimer),
            new NumberInput("Stun", CheatSheetInputInfo.StunTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatStunTimer),
            new NumberInput("Flatten", CheatSheetInputInfo.FlattenTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatFlattenTimer),
            new NumberInput("Flatten attack", CheatSheetInputInfo.FlattenAttackTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatFlattenAttackTimer),
            new NumberInput("Dumb", CheatSheetInputInfo.DumbTimerTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatDumbTimer)
        ]),
        new InputGroup("Combat",
        [
            new NumberInput("Finisher goal", CheatSheetInputInfo.FinisherGoalTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatFinisherGoal),
            new NumberInput("Finisher progress", CheatSheetInputInfo.FinisherProgressTooltip, CheatSheetInputInfo.COMBAT_TIMER_MIN, CheatSheetInputInfo.COMBAT_TIMER_MAX, Cheats.CombatFinisherProgress),
            new NumberInput("Cooldown", CheatSheetInputInfo.CooldownTooltip, CheatSheetInputInfo.COOLDOWN_MIN, CheatSheetInputInfo.COOLDOWN_MAX, Cheats.CombatCooldown),
            new NumberInput("Status effects", CheatSheetInputInfo.StatusEffectsTooltip, CheatSheetInputInfo.STATUS_EFFECTS_MIN, CheatSheetInputInfo.STATUS_EFFECTS_MAX, Cheats.CombatStatusEffects)
        ])
    ];

    private static IEnumerable<object> CreateSlot(InventorySlotViewModel slot) =>
    [
        new ListInput($"Slot {slot.SlotNumber}", InventoryItemCatalog.Items, slot.ItemType, () => InventoryItemCatalog.Items.FirstOrDefault(item => item.Id == slot.ItemType.Value), item => slot.ItemType.Value = ((InventoryItemOption)item).Id),
        new NumberInput("Amount", CheatSheetInputInfo.ItemAmountTooltip, CheatSheetInputInfo.ITEM_AMOUNT_MIN, CheatSheetInputInfo.ITEM_AMOUNT_MAX, slot.ItemAmount)
    ];
}