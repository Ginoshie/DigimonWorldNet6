using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using DigimonWorld.Frontend.WPF;
using DigimonWorld.Frontend.WPF.Services;
using Frontend.WPF.Tests.Emulator;
using Frontend.WPF.Tests.MusicPlayer;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;

namespace Frontend.WPF.Tests;

/// <summary>
/// Saved settings live in the user profile, so pin the ones tests depend on instead of inheriting the developer's own.
/// </summary>
[SetUpFixture]
public sealed class TestSetup
{
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.EmulatorLinkConfig.EmulatorLinkSyncMode = EmulatorLinkSyncMode.Auto;
        UserConfigurationManager.TamerVisionConfig.ShowEvo = false;
        UserConfigurationManager.ChangeDigiRadarConfig(config =>
        {
            ShowEverything(config);
            config.ShowChargeAreas = true;
        });
        UserConfigurationManager.ChangeDigiMapConfig(config =>
        {
            ShowEverything(config);
            config.ShowUnrecruitedResidents = config.ShowRoutes = true;
            config.DiscPath = null;
            config.UsesDiscOfEmulator = false;
            config.SyncScreen = false;
        });

        // Never attach to the developer's own emulator.
        UserConfigurationManager.EmulatorLinkConfig.SelectedProcessName = FakeEmulatorProcess.PROCESS_NAME;

        // The music player keeps the shared fake; sound effects get one of their own.
        SoundOutputFactory.Create = () => FakeSoundOutput.Instance;
        RuntimeHelpers.RunClassConstructor(typeof(DigimonWorld.Frontend.WPF.Services.MusicPlayer).TypeHandle);
        SoundOutputFactory.Create = () => new FakeSoundOutput();

        // Never overwrite the developer's own settings.
        UserConfigurationManager.ConfigFilePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "test-userconfig.json");

        // The app does this at startup; Digimon names in RAM are Shift-JIS.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        // Lets pack:// image URIs resolve to the app's resources instead of the test host's.
        typeof(Application).GetField("_resourceAssembly", BindingFlags.NonPublic | BindingFlags.Static)?.SetValue(null, typeof(App).Assembly);

        StartApp();

        static void ShowEverything(ScreenConfig config)
        {
            config.ShowPlayer = config.ShowItems = config.ShowRecruits = config.ShowResidents = config.ShowEnemies = true;
            config.ShowItemLabels = config.ShowRecruitLabels = config.ShowResidentLabels = config.ShowEnemyLabels = config.ShowPercentages = config.ShowLearnableMoves = config.ShowUnlearnableMoves = true;
        }
    }

    /// <summary>
    /// Views need the app's resources, and some view models use its dispatcher, so it keeps running on a thread of its own.
    /// </summary>
    private static void StartApp()
    {
        ManualResetEventSlim ready = new();

        Thread appThread = new(() =>
        {
            // Creating the app queues its OnStartup, which would open the main window and connect to an emulator.
            List<DispatcherOperation> startup = [];
            DispatcherHookEventHandler capture = (_, e) => startup.Add(e.Operation);
            Dispatcher.CurrentDispatcher.Hooks.OperationPosted += capture;
            App app = new();
            Dispatcher.CurrentDispatcher.Hooks.OperationPosted -= capture;
            startup.ForEach(operation => operation.Abort());

            app.InitializeComponent();
            ready.Set();
            Dispatcher.Run();
        }) { IsBackground = true };

        appThread.SetApartmentState(ApartmentState.STA);
        appThread.Start();
        ready.Wait();
    }
}