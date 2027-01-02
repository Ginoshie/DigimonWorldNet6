using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DigimonWorld.Frontend.Handheld.Pages;
using DigimonWorld.Frontend.Handheld.Setup;
using Frontend.WPF.Tests.DigiRadar;
using Frontend.WPF.Tests.RetroArch;
using MemoryAccess.Core;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class SetupTests
{
    private FakeDevice _device = null!;
    private FakeRetroArch _retroArch = null!;

    [SetUp]
    public void SetUp()
    {
        _device = new FakeDevice();
        _retroArch = new FakeRetroArch { Game = null };
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp = false;
        UserConfigurationManager.EmulatorLinkConfig.BeetlePsxIsSetUp = false;
        UserConfigurationManager.EmulatorLinkConfig.Core = RetroArchCore.PcsxRearmed;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = null;
    }

    [TearDown]
    public void TearDown()
    {
        _retroArch.Dispose();
        RetroArchDevice.Current = null;
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp = false;
        UserConfigurationManager.EmulatorLinkConfig.BeetlePsxIsSetUp = false;
        UserConfigurationManager.EmulatorLinkConfig.Core = RetroArchCore.PcsxRearmed;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = null;
    }

    [AvaloniaTest]
    public void Steps_ShouldOpenOneByOne()
    {
        // Arrange
        _retroArch.IsFrozen = true;
        SetupViewModel sut = Create();

        // Act & Assert
        sut.IsShown.ShouldBeTrue();
        Open(sut).ShouldBe("Install RetroArch");

        Act(sut, 0);
        Open(sut).ShouldBe("Allow file access");

        Act(sut, 1);
        sut.Show();
        Open(sut).ShouldBe("Turn on Network Commands");

        Act(sut, 2);
        _device.IsOpened.ShouldBeTrue();
        _retroArch.IsFrozen = false;
        sut.Refresh();
        WaitUntil(() => Open(sut) == "Install the PlayStation core");

        Act(sut, 3);
        sut.IsReady.ShouldBeTrue();
        _retroArch.HasCore.ShouldBeTrue();
        Create().IsShown.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void Steps_ShouldEachTellWhatToDo()
    {
        // Arrange
        SetupViewModel sut = Create();

        // Assert
        sut.Steps.Select(step => (step.Title, step.ButtonText)).ShouldBe(
            [("Install RetroArch", "Install beta version"), ("Allow file access", "Open settings"), ("Turn on Network Commands", "Open RetroArch"), ("Install the PlayStation core", "Install")]);
        sut.Steps.Zip(["free emulator", "needs access to your files", "turn on Network Commands", "plays PlayStation games"]).ShouldAllBe(step => step.First.Text.Contains(step.Second));
    }

    [AvaloniaTest]
    public void Refresh_ShouldAskRetroArch_EachTimeItIsInstalled()
    {
        // Arrange
        SetupViewModel sut = Create();

        // Act & Assert: there is nothing to ask yet.
        sut.Refresh();
        Dispatcher.UIThread.RunJobs();
        Thread.Sleep(100);
        _retroArch.Commands.ShouldBeEmpty();

        // Act & Assert: every time the user did something else.
        _retroArch.IsFrozen = true;
        _device.CurrentState = RetroArchState.Ready;
        _device.IsAllowed = true;
        sut.Refresh();
        Open(sut).ShouldBe("Turn on Network Commands");
        WaitUntil(() => Refresh(() => _retroArch.IsFrozen = false) && Open(sut) == "Install the PlayStation core");
        WaitUntil(() => Refresh(() => _retroArch.HasCore = true) && sut.IsReady);
        Open(sut).ShouldBeNull();

        bool Refresh(Action change)
        {
            change();
            sut.Refresh();

            return true;
        }
    }

    [AvaloniaTest]
    public void Status_ShouldTellTheView_WhileTheAppIsBusy()
    {
        // Arrange
        SetupViewModel sut = Create();
        List<(string? Property, bool IsBusy, bool IsIdle, string Status)> changes = [];
        sut.PropertyChanged += (_, e) => changes.Add((e.PropertyName, sut.IsBusy, sut.IsIdle, sut.Status));

        // Act
        Act(sut, 0);

        // Assert
        changes.ShouldContain((nameof(sut.IsIdle), true, false, string.Empty));
        changes.ShouldContain((nameof(sut.Status), true, false, "Downloading RetroArch..."));
        changes.ShouldContain((nameof(sut.IsIdle), false, true, "Downloading RetroArch..."));
        (sut.Status, sut.HasProblem).ShouldBe((string.Empty, false));
    }

    [AvaloniaTest]
    public void Install_ShouldTellHowFarItIs()
    {
        // Arrange
        TaskCompletionSource download = new();
        _device.Download = download.Task;
        SetupViewModel sut = Create();
        sut.Steps[0].ActCommand.Execute(null);

        // Act & Assert
        _device.Progress!.Report(0);
        WaitUntil(() => sut.Status == "Downloading RetroArch: 0%");
        _device.Progress.Report(99);
        WaitUntil(() => sut.Status == "Downloading RetroArch: 99%");
        _device.Progress.Report(100);
        WaitUntil(() => sut.Status == "Installing RetroArch...");

        // Act & Assert: a second tap does nothing, and neither does progress that comes too late.
        sut.Steps[0].ActCommand.Execute(null);
        _device.Installs.ShouldBe(1);
        download.SetResult();
        WaitUntil(() => !sut.IsBusy);
        _device.Progress.Report(50);
        Dispatcher.UIThread.RunJobs();
        sut.Status.ShouldBeEmpty();
    }

    [AvaloniaTest]
    public void Install_ShouldClearTheLastProblem_WhenTheUserTriesAgain()
    {
        // Arrange
        _device.InstallProblem = "No connection.";
        SetupViewModel sut = Create();
        Act(sut, 0);
        TaskCompletionSource download = new();
        (_device.InstallProblem, _device.Download) = (null, download.Task);

        // Act
        sut.Steps[0].ActCommand.Execute(null);

        // Assert
        (sut.HasProblem, sut.Status).ShouldBe((false, "Downloading RetroArch..."));
        download.SetResult();
        WaitUntil(() => !sut.IsBusy);
    }

    [AvaloniaTest]
    public void Install_ShouldOnlyCheckAgain_WhenRetroArchIsFromAnotherStore()
    {
        // Arrange
        _device.CurrentState = RetroArchState.FromOtherStore;
        SetupViewModel sut = Create();
        sut.Steps[0].ButtonText.ShouldBe("Check again");
        sut.Steps.Select(step => step.IsCurrent).ShouldBe([true, false, false, false]);

        // Act: the user removes it, but the button still checks what was there before.
        _device.OnState = () => _device.CurrentState = RetroArchState.Missing;
        sut.Steps[0].ActCommand.Execute(null);

        // Assert
        sut.Steps[0].ButtonText.ShouldBe("Install beta version");
        _device.Installs.ShouldBe(0);
    }

    [AvaloniaTest]
    public void Game_ShouldBeTheOneOfTheDigiRadar_UntilTheUserChoosesAnotherOne()
    {
        // Arrange
        using FakeDisc disc = new();
        UserConfigurationManager.DigiRadarConfig.DiscPath = "/sdcard/radar.bin";
        SetupViewModel sut = Create();
        (sut.HasGame, sut.GameName).ShouldBe((true, "radar.bin"));
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(disc.Path);
        List<string?> statuses = [];
        List<string?> changes = [];
        sut.PropertyChanged += (_, e) =>
        {
            changes.Add(e.PropertyName);
            statuses.Add(sut.Status);
        };

        // Act
        sut.ChooseGameCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy && sut.GameName == Path.GetFileName(disc.Path));

        // Assert
        statuses.ShouldContain("Reading your ROM...");
        new[] { nameof(sut.IsReady), nameof(sut.HasGame), nameof(sut.GameName) }.Except(changes).ShouldBeEmpty();
        File.ReadAllText(UserConfigurationManager.ConfigFilePath).ShouldContain(Path.GetFileName(disc.Path));
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = null;
        Create().GameName.ShouldBe("No ROM chosen");
    }

    [AvaloniaTest]
    public async Task View_ShouldNoticeByItself_WhenTheUserDidSomethingInAndroid()
    {
        // Arrange
        SetupViewModel sut = Create();
        Window window = new() { Width = 560, Height = 488, Content = new SetupView { DataContext = sut } };
        window.Show();

        // Act
        _device.CurrentState = RetroArchState.Ready;

        for (int attempt = 0; attempt < 50 && Open(sut) != "Allow file access"; attempt++)
        {
            await Task.Delay(100);
        }

        // Assert
        Open(sut).ShouldBe("Allow file access");

        // Act & Assert: not anymore when the setup is closed.
        window.Close();
        await Task.Delay(500);
        _device.IsAllowed = true;
        await Task.Delay(1500);
        Open(sut).ShouldBe("Allow file access");
    }

    [AvaloniaTest]
    public void Toggle_ShouldOpenOneStepAtATime()
    {
        // Arrange
        SetupViewModel sut = Create();

        // Act & Assert
        sut.ToggleCommand.Execute(sut.Steps[2]);
        sut.Steps.Where(step => step.IsOpen).ShouldBe([sut.Steps[2]]);

        sut.Refresh();
        sut.Steps[2].IsOpen.ShouldBeTrue();

        sut.ToggleCommand.Execute(sut.Steps[2]);
        Open(sut).ShouldBeNull();

        sut.Show();
        Open(sut).ShouldBe("Install RetroArch");
    }

    [AvaloniaTest]
    public void EveryText_ShouldFit([Values] RetroArchState state, [Values] bool isReady, [Values] RetroArchCore core)
    {
        // Arrange
        UserConfigurationManager.EmulatorLinkConfig.Core = core;
        UserConfigurationManager.EmulatorLinkConfig.BeetlePsxIsSetUp = isReady;
        SetupViewModel sut = isReady ? CreateReady() : Create();
        _device.CurrentState = state;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = isReady ? "/sdcard/dw1.bin" : null;
        sut.Show();
        Window window = new() { Width = 560, Height = 488, Content = new SetupView { DataContext = sut } };

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // Assert
        LayoutCheck.FindProblems(window).ShouldBeEmpty();
        ShouldNotScroll(window);
        window.Close();
    }

    [AvaloniaTest]
    public void EveryStep_ShouldFitWithoutScrolling([Values(0, 1, 2, 3)] int step, [Values] RetroArchCore core)
    {
        // Arrange
        UserConfigurationManager.EmulatorLinkConfig.Core = core;
        SetupViewModel sut = Create();
        sut.ToggleCommand.Execute(sut.Steps[step]);
        sut.Steps[step].IsOpen = true;
        Window window = new() { Width = 560, Height = 488, Content = new SetupView { DataContext = sut } };

        // Act
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // Assert
        LayoutCheck.FindProblems(window).ShouldBeEmpty();
        ShouldNotScroll(window);
        window.Close();
    }

    [AvaloniaTest]
    public void Install_ShouldSayThatItIsABetaVersion()
    {
        // Arrange
        SetupViewModel sut = Create();

        // Act & Assert
        sut.Steps[0].Text.ShouldContain("beta version");
        _device.CurrentState = RetroArchState.Outdated;
        sut.Show();
        sut.Steps[0].Text.ShouldContain("beta version");
        sut.Steps[0].Text.ShouldContain("settings stay the same");
        sut.Steps[0].ButtonText.ShouldBe("Update to beta version");
    }

    [AvaloniaTest]
    public void Setup_ShouldStartAgain_WhenRetroArchIsRemoved()
    {
        // Arrange
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp = true;

        // Act
        SetupViewModel sut = Create();

        // Assert
        sut.Steps.ShouldAllBe(step => !step.IsDone);
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void InstallCore_ShouldAskToLeaveRetroArchAlone_AndRememberTheResult()
    {
        // Arrange
        _device.CurrentState = RetroArchState.Ready;
        SetupViewModel sut = Create();
        List<string> statuses = [];
        sut.PropertyChanged += (_, _) => statuses.Add(sut.Status);

        // Act
        Act(sut, 3);

        // Assert
        statuses.ShouldContain("Installing the PlayStation core. This takes a moment, please don't touch RetroArch.");
        File.ReadAllText(UserConfigurationManager.ConfigFilePath).ShouldMatch("\"RetroArchIsSetUp\":\\s*true");
    }

    [AvaloniaTest]
    public void InstallCore_ShouldLeaveAnOpenGameAlone()
    {
        // Arrange
        _device.CurrentState = RetroArchState.Ready;
        _retroArch.Game = "playstation,dw1";
        SetupViewModel sut = Create();

        // Act
        Act(sut, 3);

        // Assert
        sut.Status.ShouldContain("close it in RetroArch first");
        _retroArch.Commands.ShouldAllBe(command => command == "GET_STATUS");
    }

    [AvaloniaTest]
    public void Install_ShouldTellWhatWentWrong()
    {
        // Arrange
        _device.InstallProblem = "No connection.";
        SetupViewModel sut = Create();

        // Act
        Act(sut, 0);

        // Assert
        sut.HasProblem.ShouldBeTrue();
        sut.Status.ShouldBe("No connection.");
        sut.Steps[0].IsOpen.ShouldBeTrue();
    }

    [AvaloniaTest]
    public void Install_ShouldNotDownload_WhenAndroidWouldRefuseIt()
    {
        // Arrange
        _device.CurrentState = RetroArchState.FromOtherStore;
        SetupViewModel sut = Create();

        // Act
        Act(sut, 0);

        // Assert
        _device.Installs.ShouldBe(0);
        sut.Steps[0].Text.ShouldContain("another store");
    }

    [AvaloniaTest]
    public void ChooseGame_ShouldTellWhatIsWrong_WhenTheFileIsAnotherRegion()
    {
        // Arrange
        using FakeDisc disc = new(programName: "SLES_029.14");
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(disc.Path);
        SetupViewModel sut = Create();

        // Act
        sut.ChooseGameCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);

        // Assert
        sut.Status.ShouldContain("PAL");
        sut.HasGame.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void Start_ShouldOpenTheChosenGame()
    {
        // Arrange
        SetupViewModel sut = CreateReady();
        _device.OnStart = () => _retroArch.Game = "playstation,dw1";

        // Act
        sut.StartCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);

        // Assert
        sut.Status.ShouldBeEmpty();
        sut.IsShown.ShouldBeFalse();
        _device.StartedGame.ShouldBe("/sdcard/dw1.chd");
    }

    [AvaloniaTest]
    public void Start_ShouldAskForNetworkCommandsAgain_WhenRetroArchWasReset()
    {
        // Arrange
        SetupViewModel sut = CreateReady();
        _retroArch.HasCore = true;
        _device.OnStart = () => _retroArch.IsFrozen = true;

        // Act
        sut.StartCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);

        // Assert
        sut.HasProblem.ShouldBeTrue();
        Open(sut).ShouldBe("Turn on Network Commands");
        sut.Steps.Select(step => step.IsDone).ShouldBe([true, true, false, false]);

        _retroArch.IsFrozen = false;
        sut.Refresh();
        WaitUntil(() => sut.IsReady);
        (sut.Status, sut.HasProblem).ShouldBe((string.Empty, false));
    }

    [AvaloniaTest]
    public void Refresh_ShouldKeepWhatItKnows_WhenRetroArchIsClosed()
    {
        // Arrange
        _retroArch.IsFrozen = true;
        SetupViewModel sut = CreateReady();

        // Act
        sut.Refresh();
        Stopwatch waited = Stopwatch.StartNew();
        WaitUntil(() => waited.Elapsed.TotalSeconds > 2);

        // Assert
        sut.IsReady.ShouldBeTrue();
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp.ShouldBeTrue();
    }

    [AvaloniaTest]
    public void Core_ShouldBeInstalledAndStarted_WhenTheUserChoosesBeetlePsx()
    {
        // Arrange
        _retroArch.HasCore = true;
        _device.OnStart = () => _retroArch.Game = "playstation,dw1";
        SetupViewModel sut = CreateReady();
        sut.Show();

        // Act & Assert
        sut.UseBeetlePsxCommand.Execute(null);
        WaitUntil(() => !sut.IsReady && Open(sut) == "Install the PlayStation core");
        (sut.UsesPcsxRearmed, sut.UsesBeetlePsx).ShouldBe((false, true));
        sut.Steps.Select(step => step.IsDone).ShouldBe([true, true, true, false]);

        Act(sut, 3);
        _retroArch.HasBeetlePsx.ShouldBeTrue();
        sut.IsReady.ShouldBeTrue();
        sut.ReadyText.ShouldContain("core Beetle PSX");

        sut.StartCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);
        _device.StartedCore.ShouldBe(RetroArchCore.BeetlePsx);
    }

    [AvaloniaTest]
    public void Start_ShouldTellToUseAnotherFile_WhenBeetlePsxCannotOpenIt()
    {
        // Arrange
        _retroArch.HasCore = true;
        _retroArch.HasBeetlePsx = true;
        UserConfigurationManager.EmulatorLinkConfig.Core = RetroArchCore.BeetlePsx;
        UserConfigurationManager.EmulatorLinkConfig.BeetlePsxIsSetUp = true;
        _device.OnStart = () => _retroArch.IsFrozen = true;
        SetupViewModel sut = CreateReady();
        UserConfigurationManager.EmulatorLinkConfig.GamePath = "/sdcard/dw1.bin";

        // Act
        sut.StartCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);

        // Assert
        sut.Status.ShouldContain("Beetle PSX could not open your ROM");
        sut.IsReady.ShouldBeTrue();
    }

    [TestCase(RetroArchCore.BeetlePsx, "/sdcard/dw1.bin", ExpectedResult = true)]
    [TestCase(RetroArchCore.BeetlePsx, "/sdcard/dw1.CHD", ExpectedResult = false)]
    [TestCase(RetroArchCore.BeetlePsx, null, ExpectedResult = false)]
    [TestCase(RetroArchCore.PcsxRearmed, "/sdcard/dw1.bin", ExpectedResult = false)]
    public bool NeedsOtherGame_ShouldTellWhenTheCoreCannotOpenTheRom(RetroArchCore core, string? gamePath)
    {
        // Arrange
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
        UserConfigurationManager.EmulatorLinkConfig.Core = core;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = gamePath;

        // Act
        return Create().NeedsOtherGame;
    }

    [AvaloniaTest]
    public void Core_ShouldStayInstalled_WhenTheUserSwitchesBackWhileRetroArchIsClosed()
    {
        // Arrange
        _retroArch.IsFrozen = true;
        SetupViewModel sut = CreateReady();

        // Act
        sut.UseBeetlePsxCommand.Execute(null);
        bool isReadyWithBeetle = sut.IsReady;
        sut.UsePcsxRearmedCommand.Execute(null);

        // Assert
        isReadyWithBeetle.ShouldBeFalse();
        sut.IsReady.ShouldBeTrue();
        Create().IsShown.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void Start_ShouldNotCloseAGameThatIsOpen()
    {
        // Arrange
        _retroArch.Game = "playstation,other";
        SetupViewModel sut = CreateReady();

        // Act
        sut.StartCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);

        // Assert
        _device.StartedGame.ShouldBeNull();
        _device.IsOpened.ShouldBeTrue();
    }

    [AvaloniaTest]
    public void Setup_ShouldLieOverTheFirstPage_WhenSomethingIsMissing()
    {
        // Arrange
        RetroArchDevice.Current = _device;
        TestSetup.BindingProblems.Clear();

        // Act
        MainViewModel main = new();
        Window window = new() { Width = 620, Height = 540, Content = new MainView { DataContext = main } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // Assert
        main.Setup!.IsShown.ShouldBeTrue();
        TestSetup.BindingProblems.ShouldBeEmpty();
        main.Setup.HideCommand.Execute(null);
        main.Setup.IsShown.ShouldBeFalse();
        main.ConnectCommand.Execute(null);
        main.Setup.IsShown.ShouldBeTrue();
        window.Close();
        main.Dispose();
    }

    private SetupViewModel Create() => new(_device, new RetroArchCommands(_retroArch.Port), () => { });

    private SetupViewModel CreateReady()
    {
        _device.CurrentState = RetroArchState.Ready;
        _device.IsAllowed = true;
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp = true;
        UserConfigurationManager.EmulatorLinkConfig.GamePath = "/sdcard/dw1.chd";

        return Create();
    }

    private static void ShouldNotScroll(Window window)
    {
        ScrollViewer viewer = window.GetVisualDescendants().OfType<ScrollViewer>().First();
        viewer.Extent.Height.ShouldBeLessThanOrEqualTo(viewer.Viewport.Height);
    }

    private static string? Open(SetupViewModel sut) => sut.Steps.FirstOrDefault(step => step.IsOpen)?.Title;

    private static void Act(SetupViewModel sut, int step)
    {
        sut.Steps[step].ActCommand.Execute(null);
        WaitUntil(() => !sut.IsBusy);
    }

    private static void WaitUntil(Func<bool> condition) => SpinWait.SpinUntil(() =>
    {
        Dispatcher.UIThread.RunJobs();

        return condition();
    }, TimeSpan.FromSeconds(20)).ShouldBeTrue();

    private sealed class FakeDevice : RetroArchDevice
    {
        public RetroArchState CurrentState { get; set; } = RetroArchState.Missing;

        public bool IsAllowed { get; set; }

        public string? InstallProblem { get; set; }

        public int Installs { get; private set; }

        public bool IsOpened { get; private set; }

        public string? StartedGame { get; private set; }

        public RetroArchCore? StartedCore { get; private set; }

        public Action? OnStart { get; set; }

        /// <summary>After the app asked for the state.</summary>
        public Action? OnState { get; set; }

        public Task Download { get; set; } = Task.CompletedTask;

        public IProgress<int>? Progress { get; private set; }

        public override RetroArchState State
        {
            get
            {
                RetroArchState state = CurrentState;
                OnState?.Invoke();

                return state;
            }
        }

        public override bool HasFileAccess => IsAllowed;

        public override async Task Install(IProgress<int> progress)
        {
            if (InstallProblem != null)
            {
                throw new IOException(InstallProblem);
            }

            Installs++;
            Progress = progress;
            await Download;
            CurrentState = RetroArchState.Ready;
        }

        public override void OpenFileAccess() => IsAllowed = true;

        public override void Open() => IsOpened = true;

        public bool CanFindPath { get; set; } = true;

        public override string? FindPath(string address) => CanFindPath ? address : null;

        public override void Start(string gamePath, RetroArchCore core)
        {
            StartedCore = core;
            StartedGame = gamePath;
            OnStart?.Invoke();
        }

        public override void ReturnToGame()
        {
        }
    }

    [AvaloniaTest]
    public void InstallCore_ShouldTellWhatWentWrong_WhenRetroArchDoesNotAnswerOrHasAnotherMenu()
    {
        // Arrange
        _device.CurrentState = RetroArchState.Ready;
        _retroArch.IsFrozen = true;
        SetupViewModel sut = Create();

        // Act & Assert
        Act(sut, 3);
        sut.Status.ShouldContain("doesn't respond");

        _retroArch.IsFrozen = false;
        _retroArch.LoadCoreText = "Something else";
        Act(sut, 3);
        sut.Status.ShouldContain("could not be installed");
        sut.IsReady.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void ChooseGame_ShouldRememberTheRom_WhenItIsGoodOrCompressed()
    {
        // Arrange
        using FakeDisc disc = new();
        SetupViewModel sut = Create();
        sut.GameName.ShouldBe("No ROM chosen");

        // Act & Assert
        Choose(disc.Path);
        sut.GameName.ShouldBe(Path.GetFileName(disc.Path));
        sut.HasProblem.ShouldBeFalse();

        // A compressed file can't be checked, so RetroArch decides.
        Choose("/sdcard/Digimon.CHD");
        UserConfigurationManager.EmulatorLinkConfig.GamePath.ShouldBe("/sdcard/Digimon.CHD");

        Choose("/sdcard/missing.bin");
        sut.Status.ShouldBe("This file can't be opened, choose another ROM.");
        UserConfigurationManager.EmulatorLinkConfig.GamePath.ShouldBe("/sdcard/Digimon.CHD");

        _device.CanFindPath = false;
        Choose(disc.Path);
        sut.Status.ShouldContain("RetroArch can't open a file from this place");

        // Nothing changes when the user closes the list of files.
        DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(null);
        string status = sut.Status;
        sut.ChooseGameCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        sut.Status.ShouldBe(status);

        void Choose(string path)
        {
            DigiRadarPageViewModel.ChooseFile = () => Task.FromResult<string?>(path);
            sut.ChooseGameCommand.Execute(null);
            WaitUntil(() => !sut.IsBusy);
        }
    }

    [AvaloniaTest]
    public void Start_ShouldDoNothing_WhenTheSetupIsNotReady()
    {
        // Arrange
        UserConfigurationManager.EmulatorLinkConfig.GamePath = "/sdcard/dw1.chd";
        SetupViewModel sut = Create();

        // Act
        sut.StartCommand.Execute(null);

        // Assert
        sut.IsBusy.ShouldBeFalse();
        _device.StartedGame.ShouldBeNull();
    }
}