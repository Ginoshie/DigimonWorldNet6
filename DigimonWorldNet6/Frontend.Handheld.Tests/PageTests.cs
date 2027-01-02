using System.Globalization;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DigimonWorld.Evolution.Calculator.Core.EvolutionPaths;
using DigimonWorld.Frontend.Common.CheatSheet;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Common.EvolutionTree;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Inputs;
using DigimonWorld.Frontend.Handheld.Pages;
using Domain;
using Frontend.WPF.Tests;
using Frontend.WPF.Tests.DigiRadar;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.Handheld.Tests;

/// <summary>The view models of the pages, without their screens.</summary>
[TestFixture]
public sealed class PageTests
{
    [TearDown]
    public void TearDown()
    {
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        EmulatorLinkEventHub.SignalEmulatorWaitsForSave(false);
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.EvolutionCalculator;
        UserConfigurationManager.SetAutoDetectGameVariant(true);
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
        Session.HistoricEvolutions.Clear();
    }

    [AvaloniaTest]
    public void Settings_ShouldEachChangeTheirOwnValue_AndBeSaved()
    {
        // Arrange
        using SettingsViewModel sut = new();
        (string Label, Func<UserConfiguration, object> Read, (string Choice, object Value)[] Choices)[] settings =
        [
            ("Start page", config => config.GeneralConfig.StartPage, [("Tamer Vision", StartPage.TamerVision), ("Calculator", StartPage.EvolutionCalculator), ("Evo Tree", StartPage.EvoTree), ("Digi-Radar", StartPage.DigiRadar), ("Cheat Sheet", StartPage.CheatSheet), ("Training", StartPage.Training)]),
            ("Narrator mode", config => config.SpeakingSimulatorConfig.NarratorMode, [("Speech", NarratorMode.Speech), ("Instant", NarratorMode.Instant)]),
            ("Calculator sync", config => config.EmulatorLinkConfiguration.EmulatorLinkSyncMode, [("Auto", EmulatorLinkSyncMode.Auto), ("Manual", EmulatorLinkSyncMode.Manual)]),
            ("Detection", config => config.EvolutionCalculatorConfig.AutoDetectGameVariant, [("Auto detect", true), ("Manual", false)]),
            ("Game", config => config.EvolutionCalculatorConfig.GameVariant, [("Original", GameVariant.Original), ("Vice", GameVariant.Vice)])
        ];
        (string Label, Func<DigiRadarConfig, bool> Read)[] shown =
        [
            ("Player", config => config.ShowPlayer),
            ("Items", config => config.ShowItems),
            ("Recruits", config => config.ShowRecruits),
            ("Residents", config => config.ShowResidents),
            ("Missing residents", config => config.ShowUnrecruitedResidents),
            ("Enemies", config => config.ShowEnemies),
            ("Item labels", config => config.ShowItemLabels),
            ("Recruit labels", config => config.ShowRecruitLabels),
            ("Resident labels", config => config.ShowResidentLabels),
            ("Enemy labels", config => config.ShowEnemyLabels),
            ("Spawn chances", config => config.ShowPercentages),
            ("Learnable moves", config => config.ShowLearnableMoves),
            ("Unlearnable moves", config => config.ShowUnlearnableMoves),
            ("Walking routes", config => config.ShowRoutes)
        ];
        sut.Groups.Select(group => group.Title).ShouldBe(["General", "Game version", "Digi-Radar"]);
        List<ChoiceInput> inputs = sut.Groups.SelectMany(group => group.Inputs).OfType<ChoiceInput>().ToList();
        List<CheckInput> checks = sut.Groups.SelectMany(group => group.Inputs).OfType<CheckInput>().ToList();
        inputs.Select(input => input.Label).ShouldBe(settings.Select(setting => setting.Label));
        checks.Select(input => input.Label).ShouldBe(["Myotismon patch", "Panjyamon patch", .. shown.Select(setting => setting.Label)]);

        // Act & Assert: every choice, and then the first one again.
        foreach ((string label, Func<UserConfiguration, object> read, (string Choice, object Value)[] choices) in settings)
        {
            ChoiceInput input = inputs.Single(input => input.Label == label);
            input.Choices.Select(choice => choice.Text).ShouldBe(choices.Select(choice => choice.Choice), label);

            foreach ((string text, object value) in choices.Append(choices[0]))
            {
                input.Choices.Single(choice => choice.Text == text).SelectCommand.Execute(null);
                read(UserConfigurationManager.GetConfiguration()).ShouldBe(value, label);
                input.Choices.Where(choice => choice.IsSelected).ShouldHaveSingleItem().Text.ShouldBe(text, label);
            }
        }

        // Act & Assert: every check box changes only its own setting, and then back again.
        foreach ((string label, Func<DigiRadarConfig, bool> read) in shown)
        {
            CheckInput check = checks.Single(input => input.Label == label);
            bool[] before = ReadAll();

            check.ShouldTellEveryChange(() => check.ToggleCommand.Execute(null));
            read(UserConfigurationManager.GetConfiguration().DigiRadarConfig).ShouldBe(check.IsChecked, label);
            ReadAll().Zip(before).Count(pair => pair.First != pair.Second).ShouldBe(1, label);

            check.ToggleCommand.Execute(null);
            ReadAll().ShouldBe(before, label);
        }

        bool[] ReadAll() => shown.Select(setting => setting.Read(UserConfigurationManager.GetConfiguration().DigiRadarConfig)).ToArray();
    }

    [AvaloniaTest]
    public void GameVersion_ShouldOnlyBeChosen_WhenItIsNotDetected()
    {
        // Arrange
        using SettingsViewModel sut = new();
        Dictionary<string, ISetting> inputs = sut.Groups[1].Inputs.Cast<ISetting>().ToDictionary(input => input.Label);
        ChoiceInput game = (ChoiceInput)inputs["Game"];
        HashSet<string?> told = [];
        game.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        game.Choices[0].PropertyChanged += (_, e) => told.Add(e.PropertyName);

        // Act & Assert: the patches are for Vice.
        EnabledInputs().ShouldBe(["Detection"]);
        Choose("Detection", "Manual");
        told.ShouldBe([nameof(ChoiceInput.IsEnabled), nameof(Choice.IsSelected)], ignoreOrder: true);
        EnabledInputs().ShouldBe(["Detection", "Game"]);
        Choose("Game", "Vice");
        EnabledInputs().ShouldBe(["Detection", "Game", "Myotismon patch", "Panjyamon patch"]);

        // Act & Assert: each patch is added to the rest, and taken away from it.
        Toggle("Myotismon patch", true);
        Toggle("Panjyamon patch", true);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch);
        Toggle("Myotismon patch", false);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice | GameVariant.PanjyamonPatch);
        Toggle("Panjyamon patch", false);
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice);

        // Act & Assert: the game is detected after all.
        told.Clear();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        Dispatcher.UIThread.RunJobs();
        told.ShouldContain(nameof(Choice.IsSelected));

        void Choose(string label, string choice)
        {
            ChoiceInput input = (ChoiceInput)inputs[label];
            input.Choices.Single(option => option.Text == choice).SelectCommand.Execute(null);
            input.Choices.Single(option => option.IsSelected).Text.ShouldBe(choice);
        }

        void Toggle(string label, bool expected)
        {
            CheckInput input = (CheckInput)inputs[label];
            input.ToggleCommand.Execute(null);
            input.IsChecked.ShouldBe(expected);
        }

        IEnumerable<string> EnabledInputs() => inputs.Values.Where(input => input.IsEnabled).Select(input => input.Label);
    }

    [AvaloniaTest]
    public void Calculator_ShouldPutEveryNumberInItsOwnStat()
    {
        // Arrange
        using CalculatorPageViewModel sut = new();
        List<NumberInput> inputs = sut.Groups.ShouldHaveSingleItem().Inputs.Cast<NumberInput>().ToList();
        (string Label, Func<string> Read, long Maximum, string Hint)[] expected =
        [
            (StatLabel.HP, () => sut.Calculator.Hp, 9999, CalculatorTooltip.HP),
            (StatLabel.SPEED, () => sut.Calculator.Speed, 999, CalculatorTooltip.SPEED),
            (StatLabel.HAPPINESS, () => sut.Calculator.Happiness, 100, CalculatorTooltip.HAPPINESS),
            (StatLabel.MP, () => sut.Calculator.Mp, 9999, CalculatorTooltip.MP),
            (StatLabel.BRAINS, () => sut.Calculator.Brains, 999, CalculatorTooltip.BRAINS),
            (StatLabel.DISCIPLINE, () => sut.Calculator.Discipline, 100, CalculatorTooltip.DISCIPLINE),
            (StatLabel.OFF, () => sut.Calculator.Off, 999, CalculatorTooltip.OFFENSE),
            (StatLabel.WEIGHT, () => sut.Calculator.Weight, 99, CalculatorTooltip.WEIGHT),
            (StatLabel.BATTLES, () => sut.Calculator.Battles, CheatSheetInputInfo.BATTLES_MAX, CalculatorTooltip.BATTLES),
            (StatLabel.DEF, () => sut.Calculator.Def, 999, CalculatorTooltip.DEFENSE),
            (StatLabel.CARE_MISTAKES, () => sut.Calculator.CareMistakes, 9999, CalculatorTooltip.CARE_MISTAKES),
            (StatLabel.TECHNIQUES, () => sut.Calculator.Techniques, 56, CalculatorTooltip.TECHNIQUES)
        ];
        inputs.Select(input => (input.Label, input.Maximum, input.Hint, input.CanBeLocked)).ShouldBe(expected.Select(stat => (stat.Label, stat.Maximum, stat.Hint, false)));

        // Act: another number for every stat.
        for (int index = 0; index < inputs.Count; index++)
        {
            inputs[index].Value = 20 + index;
        }

        // Assert
        expected.Select(stat => stat.Read()).ShouldBe(Enumerable.Range(20, 12).Select(number => number.ToString(CultureInfo.InvariantCulture)));
        inputs.Select(input => input.Value).ShouldBe(Enumerable.Range(20, 12).Select(number => (long)number));

        // Act & Assert: the number follows the calculator, and Jijimon says his text again.
        inputs[0].ShouldTellEveryChange(() => sut.Calculator.Hp = "77");
        inputs[0].Text.ShouldBe("77");
    }

    [AvaloniaTest]
    public void CheatSheet_ShouldPutEveryNumberInItsOwnValue()
    {
        // Arrange: the names that are shorter or clearer here than in the desktop app.
        Dictionary<string, string> others = new()
        {
            ["HP"] = "Current HP", ["Max HP"] = "HP", ["MP"] = "Current MP", ["Max MP"] = "MP", ["Lifespan (h)"] = "Lifespan", ["Evo age (h)"] = "Evolution Age (h)", ["Poison"] = "Poison Timer", ["Confused"] = "Confused Timer",
            ["Stun"] = "Stun Timer", ["Flatten"] = "Flatten Timer", ["Flatten attack"] = "Flatten Attack Timer", ["Dumb"] = "Dumb Timer"
        };
        using CheatSheetPageViewModel sut = new();
        sut.Sections.Select(section => section.Text).ShouldBe(["Digimon", "Evolution", "Moves", "Recruits", "Tamer", "Technical", "Combat"]);
        List<(string Label, ILockableValue Value)> values = typeof(CheatSheetViewModel).GetProperties().Where(property => property.PropertyType.IsAssignableTo(typeof(ILockableValue)))
            .Select(property => (ILockableValue)property.GetValue(sut.Cheats)!)
            .Concat(sut.Cheats.InventorySlots.SelectMany(slot => new ILockableValue[] { slot.ItemType, slot.ItemAmount }))
            .Select(value => ((string)value.GetType().GetProperty("Label")!.GetValue(value)!, value)).ToList();
        List<string> wrong = [];
        List<string> used = [];
        HashSet<NumberInput> inputs = [];

        // Act
        foreach (Choice section in sut.Sections)
        {
            section.SelectCommand.Execute(null);
            sut.Sections.Where(choice => choice.IsSelected).ShouldHaveSingleItem().ShouldBe(section);

            // What counts for the evolution is in two sections.
            foreach (NumberInput input in sut.Groups.SelectMany(group => group.Inputs).OfType<NumberInput>().Where(inputs.Add))
            {
                input.CanBeLocked.ShouldBeTrue();
                input.IsLocked = true;
                string locked = values.Where(value => value.Value.IsLocked).ShouldHaveSingleItem().Label;
                input.IsLocked = false;
                used.Add(locked);

                if (!locked.Equals(others.GetValueOrDefault(input.Label, input.Label), StringComparison.OrdinalIgnoreCase) && !(input.Label == "Amount" && locked.EndsWith("Amount", StringComparison.Ordinal)))
                {
                    wrong.Add($"{input.Label} is {locked}");
                }

                // The range is only left out of the hint when it is the same.
                if (input.Hint.Length == 0 || input.Hint.Contains("Allowed range"))
                {
                    wrong.Add($"{input.Label}: {input.Range} But its hint says {input.Hint}");
                }
            }
        }

        // Assert
        wrong.ShouldBeEmpty();
        used.ShouldBeUnique();
        used.Count.ShouldBeGreaterThan(70);
    }

    [AvaloniaTest]
    public void CheatSheet_ShouldHaveEveryPresetOnce_WithItsOwnCommand()
    {
        // Arrange
        using CheatSheetPageViewModel sut = new();
        CheatSheetViewModel cheats = sut.Cheats;
        (string Text, ICommand Command)[] expected =
        [
            ("Max stats", cheats.MaxStatsCommand), ("Heal", cheats.HealCommand), ("Max happiness", cheats.MaxHappinessCommand), ("Max discipline", cheats.MaxDisciplineCommand),
            ("Feed", cheats.FeedCommand), ("Full energy", cheats.FullEnergyCommand), ("Clear virus", cheats.ClearVirusCommand), ("Clear mistakes", cheats.CleanSlateCommand),
            ("Max lives", cheats.MaxLivesCommand), ("Age 0", cheats.NewbornCommand), ("Min lifespan", cheats.MinLifespanCommand), ("Max lifespan", cheats.MaxLifespanCommand),
            ("Reset", cheats.ResetEvolutionTimerCommand), ("Evolve", cheats.ReadyEvolutionTimerCommand), ("Weight", cheats.IdealWeightCommand), ("Mistakes", cheats.IdealCareMistakesCommand),
            ("Learn all", cheats.LearnAllTechniquesCommand), ("Forget all", cheats.ForgetAllTechniquesCommand), .. cheats.TechniqueGroups.Select(group => ($"Learn all {group.Name}", group.ToggleCommand)),
            ("Recruit all", cheats.RecruitAllCommand), ("Clear all", cheats.ClearRecruitmentsCommand), .. cheats.RecruitmentZonesLeft.Concat(cheats.RecruitmentZonesRight).Select(zone => ($"Recruit all of {zone.Name}", zone.ToggleCommand)),
            ("Min bits", cheats.MinBitsCommand), ("Max bits", cheats.MaxBitsCommand), ("Min level", cheats.MinTamerLevelCommand), ("Max level", cheats.MaxTamerLevelCommand)
        ];
        List<InputGroup> groups = [];

        // Act
        foreach (Choice section in sut.Sections)
        {
            section.SelectCommand.Execute(null);
            groups.AddRange(sut.Groups);
        }

        // Assert
        List<object> inputs = groups.SelectMany(group => group.Inputs).ToList();
        inputs.OfType<ActionsInput>().SelectMany(input => input.Buttons).Select(button => (button.Text, button.Command)).ShouldBe(expected);
        groups.Select(group => group.Title).ShouldAllBe(name => name.Length > 0);
        groups.Select(group => group.Title).Where(name => name is not ("Presets" or "Stats" or "Evolution")).ShouldBeUnique();
        inputs.OfType<MemoryValueViewModel>().ShouldBeUnique();
        inputs.OfType<MemoryValueViewModel>().Count().ShouldBe(cheats.ConditionFlags.Count + cheats.TechniqueGroups.Sum(group => group.Techniques.Count)
            + cheats.RecruitmentZonesLeft.Concat(cheats.RecruitmentZonesRight).Sum(zone => zone.Recruitments.Count) + 6);
    }

    [AvaloniaTest]
    public void CheatSheetLists_ShouldChangeTheirOwnValue_WhenTheUserChooses()
    {
        // Arrange
        using CheatSheetPageViewModel sut = new();
        sut.Sections.Single(section => section.Text == "Technical").SelectCommand.Execute(null);
        ListInput evolveTo = sut.Groups.SelectMany(group => group.Inputs).OfType<ListInput>().Single(input => input.Label == "Evolve To");
        EvolveTargetOption greymon = sut.Cheats.EvolveTargets.Single(target => target.Name == "Greymon");
        HashSet<string?> told = [];
        evolveTo.PropertyChanged += (_, e) => told.Add(e.PropertyName);

        // Act & Assert: the list makes it null for a moment when it closes.
        evolveTo.Selected = greymon;
        evolveTo.Selected = null;
        (sut.Cheats.SelectedEvolveTarget, evolveTo.Selected).ShouldBe((greymon, greymon));
        told.ShouldBe([nameof(ListInput.Selected)]);
        evolveTo.Options.ShouldBe(sut.Cheats.EvolveTargets);
        sut.Sections.Single(section => section.Text == "Tamer").SelectCommand.Execute(null);
        List<ListInput> slots = sut.Groups.SelectMany(group => group.Inputs).OfType<ListInput>().ToList();
        slots.Select(slot => slot.Label).ShouldBe(sut.Cheats.InventorySlots.Select(slot => $"Slot {slot.SlotNumber}"));
        slots.ShouldAllBe(slot => slot.Options == InventoryItemCatalog.Items);
        sut.Cheats.InventorySlots[1].ItemType.Value = InventoryItemCatalog.Items[5].Id;
        slots[1].Selected.ShouldBe(InventoryItemCatalog.Items[5]);
    }

    [Test]
    public void ListInput_ShouldOnlyTellTheSource_WhenAnotherOptionIsChosen()
    {
        // Arrange
        object chosen = "One";
        List<object> changes = [];
        ListInput sut = new("Test", ["One", "Two"], new NumberPadViewModel(), () => chosen, option => changes.Add(chosen = option));

        // Act
        sut.Selected = "One";
        sut.Selected = null;
        sut.Selected = "Two";

        // Assert
        changes.ShouldBe(["Two"]);
        sut.Selected.ShouldBe("Two");
    }

    [Test]
    public void NumberPad_ShouldTypeLikeACalculator()
    {
        // Arrange
        long number = 42;
        NumberPadViewModel sut = new();
        NumberInput input = new("Test", "", -10, 5000, () => number, value => number = value);
        sut.IsValid.ShouldBeFalse();

        // Act & Assert: the first key replaces the old number.
        sut.ShouldTellEveryChange(() => sut.Open(input));
        (sut.IsShown, sut.AllowsNegative, sut.Text, sut.IsValid).ShouldBe((true, true, "42", true));
        Press("7").ShouldBe("7");
        Press("0").ShouldBe("70");
        Press("back").ShouldBe("7");
        Press("minus").ShouldBe("-7");
        Press("minus").ShouldBe("7");
        Press("back").ShouldBe("");
        sut.IsValid.ShouldBeFalse();
        Press("back").ShouldBe("");
        Press("0").ShouldBe("0");
        Press("5").ShouldBe("5");

        input.ShouldTellEveryChange(() => input.Value = 43);
        input.Value = 42;

        // Act & Assert: the minimum and the maximum are allowed.
        Type("5000").ShouldBeTrue();
        Type("5001").ShouldBeFalse();
        Type("10").ShouldBeTrue();
        Press("minus");
        sut.IsValid.ShouldBeTrue();
        Type("11");
        Press("minus");
        sut.IsValid.ShouldBeFalse();
        sut.SaveCommand.Execute(null);
        (number, sut.IsShown).ShouldBe((42, true));

        // Act & Assert: the range is only there for a wrong number.
        (sut.RangeIsShown, input.Range).ShouldBe((true, "Allowed range -10–5000."));
        Type("5000");
        sut.RangeIsShown.ShouldBeFalse();
        "back back back back minus".Split(' ').ToList().ForEach(key => Press(key));
        sut.RangeIsShown.ShouldBeFalse();
        Type("5001");
        sut.RangeIsShown.ShouldBeTrue();
        "1234567890123".ToList().ForEach(digit => Press(digit.ToString()));
        sut.Text.Length.ShouldBe(12);

        // Act & Assert: a number that was too high for the last value can be right for the next one.
        Type("6000").ShouldBeFalse();
        sut.CancelCommand.Execute(null);
        sut.ShouldTellEveryChange(() => sut.Open(new NumberInput("Test", "", 0, 9000, () => 6000, _ => { })));
        sut.IsValid.ShouldBeTrue();

        // Act & Assert: a changed old number, saving and stopping.
        sut.Open(input);
        Press("back").ShouldBe("4");
        Press("1").ShouldBe("41");
        sut.ShouldTellEveryChange(() => sut.SaveCommand.Execute(null));
        (number, sut.IsShown, sut.AllowsNegative).ShouldBe((41, false, false));
        sut.Open(input);
        Press("9");
        sut.CancelCommand.Execute(null);
        (number, sut.IsShown).ShouldBe((41, false));
        sut.Open(new NumberInput("Test", "", 0, 9, () => 1, _ => { }));
        sut.AllowsNegative.ShouldBeFalse();

        string Press(string key)
        {
            sut.ShouldTellEveryChange(() => sut.PressCommand.Execute(key));

            return sut.Text;
        }

        bool Type(string text)
        {
            sut.Open(input);
            text.ToList().ForEach(digit => Press(digit.ToString()));

            return sut.IsValid;
        }
    }

    [AvaloniaTest]
    public void ConnectionText_ShouldTellWhatToDo_WhileThereIsNoConnection()
    {
        // Arrange
        using MainViewModel sut = new();
        Dispatcher.UIThread.RunJobs();
        (sut.IsConnected, sut.WaitsForSave, sut.ConnectionText).ShouldBe((false, false, "Not connected. Start the game, or tap here for the setup."));

        // Act & Assert
        sut.ConnectionIsShown.ShouldBeTrue();
        sut.ShouldTellEveryChange(() => sut.CloseConnectionCommand.Execute(null));
        sut.ConnectionIsShown.ShouldBeFalse();
        Signal(() => EmulatorLinkEventHub.SignalEmulatorWaitsForSave(true), "the game is found");
        sut.ConnectionIsShown.ShouldBeTrue();
        (sut.WaitsForSave, sut.ConnectionText).ShouldBe((true, "Game found. Load your save, or start a new game, to connect."));
        Signal(() => EmulatorLinkEventHub.SignalEmulatorConnected(true), "the save is loaded");
        sut.IsConnected.ShouldBeTrue();
        Signal(() => EmulatorLinkEventHub.SignalEmulatorInvalidRomDetected(), "another game is open");
        sut.ConnectionText.ShouldBe("This game is not the US version of Digimon World. Open another ROM in RetroArch.");

        void Signal(Action signal, string when) => sut.ShouldTellEveryChange(() =>
        {
            signal();
            Dispatcher.UIThread.RunJobs();
        }, when);
    }

    [AvaloniaTest]
    public void Menu_ShouldKeepEveryPage_AndOnlyMarkTheOpenOne()
    {
        // Arrange
        MainViewModel sut = new();
        sut.Tabs.Select(tab => tab.Name).ShouldBe(["Tamer Vision", "Calculator", "Evo Tree", "Digi-Radar", "Cheat Sheet", "Training", "Settings"]);
        sut.Tabs.ShouldAllBe(tab => DigimonWorld.Frontend.Handheld.HandheldPlatform.GetImage(tab.IconPath) != null);
        sut.Tabs.Where(tab => tab.IsOpened).ShouldHaveSingleItem().Name.ShouldBe("Calculator");

        // Act & Assert
        foreach (PageTab tab in sut.Tabs)
        {
            sut.ShouldTellEveryChange(() => tab.ShouldTellEveryChange(() => tab.SelectCommand.Execute(null)));
            sut.Page.ShouldBeSameAs(tab.Page);
            sut.Tabs.Where(other => other.IsSelected).ShouldHaveSingleItem().ShouldBe(tab);
            DigiRadarPageViewModel? radar = (DigiRadarPageViewModel?)(sut.Tabs[3].IsOpened ? sut.Tabs[3].Page : null);
            radar?.IsShown.ShouldBe(tab == sut.Tabs[3]);
        }

        // Act & Assert: what lies over the page.
        sut.ShouldTellEveryChange(() => sut.ShowHistoricEvolutionsCommand.Execute(null));
        sut.HistoricEvolutionsAreShown.ShouldBeTrue();
        sut.HideHistoricEvolutionsCommand.Execute(null);
        sut.HistoricEvolutionsAreShown.ShouldBeFalse();
        sut.Setup.ShouldBeNull();
        sut.ShouldTellEveryChange(() => sut.ConnectCommand.Execute(null));
        sut.HelpIsShown.ShouldBeTrue();
        sut.HideHelpCommand.Execute(null);
        sut.HelpIsShown.ShouldBeFalse();
        sut.ShouldTellEveryChange(() => sut.ShowAboutCommand.Execute(null));
        sut.AboutIsShown.ShouldBeTrue();
        sut.HideAboutCommand.Execute(null);
        sut.AboutIsShown.ShouldBeFalse();

        // Act & Assert: a closed app does nothing anymore.
        sut.Dispose();
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Dispatcher.UIThread.RunJobs();
        sut.IsConnected.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void RepeatButton_ShouldGoBackToTheIntroduction_WhenJijimonToldTheResult()
    {
        // Arrange
        using MainViewModel sut = new();
        Window window = new() { Width = 720, Height = 1240, Content = new MainView { DataContext = sut } };
        window.Show();
        CalculatorPageViewModel page = (CalculatorPageViewModel)sut.Page!;
        page.Calculator.SetEvolutionResult.Execute(null);
        Dispatcher.UIThread.RunJobs();
        page.Calculator.JijimonText.ShouldNotContain("Then tap Calculate");

        // Act
        Button button = window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "Repeat");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // Assert
        page.Calculator.JijimonText.ShouldContain("Then tap Calculate");
        window.Close();
    }

    [AvaloniaTest]
    public void Page_ShouldSayItsTextAgain_WhenTheUserComesBack()
    {
        // Arrange
        using MainViewModel sut = new();
        CalculatorPageViewModel page = (CalculatorPageViewModel)sut.Page!;
        page.Calculator.JijimonText.ShouldContain("Then tap Calculate");
        int changes = 0;
        page.Calculator.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(page.Calculator.JijimonText) ? 1 : 0;

        // Act & Assert
        sut.Tabs[1].SelectCommand.Execute(null);
        changes.ShouldBe(0);
        sut.Tabs[2].SelectCommand.Execute(null);
        sut.Tabs[1].SelectCommand.Execute(null);
        changes.ShouldBeGreaterThan(0);
        page.Calculator.JijimonText.ShouldContain("Then tap Calculate");
    }

    [AvaloniaTest]
    public void EvoTree_ShouldExplainASpecialEvolution_UntilItIsTappedAgain()
    {
        // Arrange
        using EvoTreePageViewModel sut = new();
        Dispatcher.UIThread.RunJobs();
        string intro = sut.GabumonText;
        intro.ShouldBe(GabumonEvoTreeHelperNarratorText.HANDHELD_NOT_CONNECTED_TEXT);
        SpecialEvolutionInfo special = sut.Tree.SpecialEvolutions.First();

        // Act & Assert
        List<string?> changes = [];
        sut.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        sut.ExplainCommand.Execute(special);
        changes.ShouldBe([nameof(sut.Explained), nameof(sut.GabumonText)]);
        sut.GabumonText.ShouldBe($"{special.Name}: {special.Description}");
        sut.ExplainCommand.Execute(special);
        (sut.Explained, sut.GabumonText).ShouldBe((null, intro));

        // Act & Assert: the tree or the evolutions.
        (sut.TreeIsShown, sut.EvolutionsAreShown).ShouldBe((true, false));
        sut.ShowEvolutionsCommand.Execute(null);
        changes.ShouldContain(nameof(sut.TreeIsShown));
        changes.ShouldContain(nameof(sut.EvolutionsAreShown));
        (sut.TreeIsShown, sut.EvolutionsAreShown).ShouldBe((false, true));
        sut.ShowTreeCommand.Execute(null);
        sut.TreeIsShown.ShouldBeTrue();

        // Act & Assert: connected, Gabumon is no longer the example.
        HashSet<string?> told = [];
        sut.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Dispatcher.UIThread.RunJobs();
        told.ShouldContain(nameof(sut.GabumonText));
        sut.GabumonText.ShouldBe(GabumonEvoTreeHelperNarratorText.HANDHELD_CONNECTED_TEXT);

        // Act & Assert: another Digimon has other evolutions, and nothing is explained anymore.
        told.Clear();
        sut.ExplainCommand.Execute(special);
        typeof(EvoTreeHelperViewModel).GetProperty(nameof(EvoTreeHelperViewModel.CurrentDigimon))!.SetValue(sut.Tree, DigimonName.Agumon);
        sut.Explained.ShouldBeNull();

        // Act & Assert: a closed page does nothing anymore.
        sut.Dispose();
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        Dispatcher.UIThread.RunJobs();
        sut.GabumonText.ShouldBe(GabumonEvoTreeHelperNarratorText.HANDHELD_CONNECTED_TEXT);
    }

    [AvaloniaTest]
    public void DigiRadar_ShouldGoToTheMap_WhenAScreenIsChosen()
    {
        // Arrange
        using FakeDisc disc = new();
        UserConfigurationManager.DigiRadarConfig.DiscPath = disc.Path;
        using DigiRadarPageViewModel sut = new();
        (sut.IsReading, sut.AsksForFile, sut.FileProblem).ShouldBe((true, false, string.Empty));
        SpinWait.SpinUntil(() =>
        {
            Dispatcher.UIThread.RunJobs();

            return !sut.IsReading;
        }, TimeSpan.FromSeconds(10)).ShouldBeTrue();
        Parts().ShouldBe((true, false, false));
        (sut.HasDisc, sut.AsksForFile).ShouldBe((true, false));
        UserConfigurationManager.DigiRadarConfig.UsesDiscOfEmulator.ShouldBeTrue("the file is the one that is open in RetroArch");

        // Act & Assert
        sut.ShouldTellEveryChange(() => sut.ShowListsCommand.Execute(null));
        Parts().ShouldBe((false, true, false));
        sut.ShouldTellEveryChange(() => sut.ShowScreensCommand.Execute(null));
        Parts().ShouldBe((false, false, true));
        sut.ShouldTellEveryChange(() => sut.SelectPlaceCommand.Execute(sut.Places[1]));
        Parts().ShouldBe((true, false, false));
        sut.SelectedPlace.ShouldBe(sut.Places[1]);
        (sut.MapWidth, sut.MapHeight).ShouldBe((548, 274));

        (bool, bool, bool) Parts() => (sut.MapIsShown, sut.ListsAreShown, sut.ScreensAreShown);
    }
}