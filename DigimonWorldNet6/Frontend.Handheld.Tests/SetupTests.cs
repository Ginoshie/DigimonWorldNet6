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
        UserConfigurationManager.EmulatorLinkConfig.GamePath = null;
    }

    [TearDown]
    public void TearDown()
    {
        _retroArch.Dispose();
        RetroArchDevice.Current = null;
        UserConfigurationManager.EmulatorLinkConfig.RetroArchIsSetUp = false;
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
    public void EveryText_ShouldFit([Values] RetroArchState state, [Values] bool isReady)
    {
        // Arrange
        SetupViewModel sut = isReady ? CreateReady() : Create();
        _device.CurrentState = state;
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
    public void EveryStep_ShouldFitWithoutScrolling([Values(0, 1, 2, 3)] int step)
    {
        // Arrange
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

        _retroArch.IsFrozen = false;
        sut.Refresh();
        WaitUntil(() => sut.IsReady);
        sut.Status.ShouldBeEmpty();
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

        public Action? OnStart { get; set; }

        public override RetroArchState State => CurrentState;

        public override bool HasFileAccess => IsAllowed;

        public override Task Install(IProgress<int> progress)
        {
            if (InstallProblem != null)
            {
                throw new IOException(InstallProblem);
            }

            Installs++;
            CurrentState = RetroArchState.Ready;

            return Task.CompletedTask;
        }

        public override void OpenFileAccess() => IsAllowed = true;

        public override void Open() => IsOpened = true;

        public override string FindPath(string address) => address;

        public override void Start(string gamePath)
        {
            StartedGame = gamePath;
            OnStart?.Invoke();
        }
    }
}