using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using DigimonWorld.Frontend.Common.ViewModelComponents;
using DigimonWorld.Frontend.Handheld.Inputs;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Frontend.Handheld.Pages;

/// <summary>Every choice is used and saved at once.</summary>
public sealed class SettingsViewModel : BaseViewModel, IDisposable
{
    private readonly IDisposable _subscription;

    public SettingsViewModel()
    {
        Groups =
        [
            new InputGroup("General",
            [
                Create("Start page", [CreateStartPage("Tamer Vision", StartPage.TamerVision), CreateStartPage("Calculator", StartPage.EvolutionCalculator), CreateStartPage("Evo Tree", StartPage.EvoTree), CreateStartPage("Digi-Radar", StartPage.DigiRadar), CreateStartPage("Cheat Sheet", StartPage.CheatSheet), CreateStartPage("Training", StartPage.Training)]),
                Create("Narrator mode", [CreateNarratorMode("Speech", NarratorMode.Speech), CreateNarratorMode("Instant", NarratorMode.Instant)]),
                Create("Calculator sync", [CreateSyncMode("Auto", EmulatorLinkSyncMode.Auto), CreateSyncMode("Manual", EmulatorLinkSyncMode.Manual)])
            ]),
            new InputGroup("Game version",
            [
                Create("Detection", [("Auto detect", () => Evolution.AutoDetectGameVariant, () => UserConfigurationManager.SetAutoDetectGameVariant(true)), ("Manual", () => !Evolution.AutoDetectGameVariant, () => UserConfigurationManager.SetAutoDetectGameVariant(false))]),
                Create("Game", [("Original", () => HasVariant(GameVariant.Original), () => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original)), ("Vice", () => HasVariant(GameVariant.Vice), () => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice))], () => !Evolution.AutoDetectGameVariant),
                CreatePatch("Myotismon patch", GameVariant.MyotismonPatch),
                CreatePatch("Panjyamon patch", GameVariant.PanjyamonPatch)
            ]),
            new InputGroup("Digi-Radar",
            [
                CreateShown("Player", config => config.ShowPlayer, (config, isShown) => config.ShowPlayer = isShown),
                CreateShown("Items", config => config.ShowItems, (config, isShown) => config.ShowItems = isShown),
                CreateShown("Recruits", config => config.ShowRecruits, (config, isShown) => config.ShowRecruits = isShown),
                CreateShown("Residents", config => config.ShowResidents, (config, isShown) => config.ShowResidents = isShown),
                CreateShown("Missing residents", config => config.ShowUnrecruitedResidents, (config, isShown) => config.ShowUnrecruitedResidents = isShown),
                CreateShown("Enemies", config => config.ShowEnemies, (config, isShown) => config.ShowEnemies = isShown),
                CreateShown("Item labels", config => config.ShowItemLabels, (config, isShown) => config.ShowItemLabels = isShown),
                CreateShown("Recruit labels", config => config.ShowRecruitLabels, (config, isShown) => config.ShowRecruitLabels = isShown),
                CreateShown("Resident labels", config => config.ShowResidentLabels, (config, isShown) => config.ShowResidentLabels = isShown),
                CreateShown("Enemy labels", config => config.ShowEnemyLabels, (config, isShown) => config.ShowEnemyLabels = isShown),
                CreateShown("Spawn chances", config => config.ShowPercentages, (config, isShown) => config.ShowPercentages = isShown),
                CreateShown("Learnable moves", config => config.ShowLearnableMoves, (config, isShown) => config.ShowLearnableMoves = isShown),
                CreateShown("Unlearnable moves", config => config.ShowUnlearnableMoves, (config, isShown) => config.ShowUnlearnableMoves = isShown),
                CreateShown("Walking routes", config => config.ShowRoutes, (config, isShown) => config.ShowRoutes = isShown)
            ])
        ];

        // The version follows the game while it is detected automatically.
        _subscription = UserConfigurationManager.CurrentEvolutionCalculatorConfig.ObserveOn(SynchronizationContext.Current!).Subscribe(_ => Refresh());
    }

    public IReadOnlyList<InputGroup> Groups { get; }

    public void Dispose() => _subscription.Dispose();

    private static EvolutionCalculatorConfig Evolution => UserConfigurationManager.EvolutionCalculatorConfig;

    private static bool HasVariant(GameVariant variant) => Evolution.GameVariant.HasFlag(variant);

    private static (string, Func<bool>, Action) CreateStartPage(string text, StartPage page) =>
        (text, () => UserConfigurationManager.GeneralConfig.StartPage == page, () => UserConfigurationManager.GeneralConfig.StartPage = page);

    private static (string, Func<bool>, Action) CreateNarratorMode(string text, NarratorMode mode) =>
        (text, () => UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode == mode, () => UserConfigurationManager.SetNarratorMode(mode));

    private static (string, Func<bool>, Action) CreateSyncMode(string text, EmulatorLinkSyncMode mode) =>
        (text, () => UserConfigurationManager.EmulatorLinkConfig.EmulatorLinkSyncMode == mode, () => UserConfigurationManager.SetEmulatorLinkSyncMode(mode));

    private CheckInput CreatePatch(string label, GameVariant patch) => CreateCheck(label, () => HasVariant(patch),
        isOn => UserConfigurationManager.SetEvolutionCalculatorMode(isOn ? Evolution.GameVariant | patch : Evolution.GameVariant & ~patch),
        () => !Evolution.AutoDetectGameVariant && HasVariant(GameVariant.Vice));

    private CheckInput CreateShown(string label, Func<DigiRadarConfig, bool> getter, Action<DigiRadarConfig, bool> setter) => CreateCheck(label,
        () => getter(UserConfigurationManager.DigiRadarConfig), isShown => UserConfigurationManager.ChangeDigiRadarConfig(config => setter(config, isShown)));

    private CheckInput CreateCheck(string label, Func<bool> isOn, Action<bool> set, Func<bool>? isEnabled = null) => new(label, isOn, value =>
    {
        set(value);
        Save();
    }, isEnabled);

    private ChoiceInput Create(string label, IReadOnlyList<(string, Func<bool>, Action)> choices, Func<bool>? isEnabled = null) => new(label, choices, Save, isEnabled);

    private void Save()
    {
        UserConfigurationManager.SaveConfiguration();
        Refresh();
    }

    private void Refresh()
    {
        foreach (ISetting setting in Groups.SelectMany(group => group.Inputs).Cast<ISetting>())
        {
            setting.Refresh();
        }
    }
}