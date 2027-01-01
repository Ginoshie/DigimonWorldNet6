using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using DigimonWorld.Frontend.Handheld;
using DigimonWorld.Frontend.Handheld.Pages;
using DigimonWorld.Frontend.Handheld.Updates;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.Handheld.Tests;

[TestFixture]
public sealed class UpdateTests
{
    private FakeUpdater _updater = null!;
    private string _version = null!;

    [SetUp]
    public void SetUp()
    {
        _updater = new FakeUpdater();
        _version = HandheldPlatform.Version;
        HandheldPlatform.Version = "1.1.0";
    }

    [TearDown]
    public void TearDown()
    {
        HandheldPlatform.Version = _version;
        AppUpdater.Current = null;
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
    }

    [AvaloniaTest]
    [TestCase("1.1.1", true)]
    [TestCase("1.10.0", true)]
    [TestCase("1.1.0", false)]
    [TestCase("1.0.9", false)]
    [TestCase(null, false)]
    public void Update_ShouldOnlyBeAvailable_WhenTheLatestVersionIsNewer(string? latest, bool expected)
    {
        // Arrange
        _updater.Latest = latest == null ? null : Version.Parse(latest);

        // Act
        UpdateViewModel sut = new(_updater);

        // Assert
        sut.IsAvailable.ShouldBe(expected);
        sut.IsShown.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void Update_ShouldNotBeAvailable_WhenTheAppCannotUpdateItself()
    {
        // Act
        UpdateViewModel sut = new(null);

        // Assert
        sut.IsAvailable.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void No_ShouldCloseTheQuestion_AndNotInstall()
    {
        // Arrange
        UpdateViewModel sut = new(_updater);
        sut.ShowCommand.Execute(null);
        sut.IsShown.ShouldBeTrue();
        sut.IsAsking.ShouldBeTrue();

        // Act
        sut.HideCommand.Execute(null);

        // Assert
        sut.IsShown.ShouldBeFalse();
        sut.IsAvailable.ShouldBeFalse();
        _updater.Installed.ShouldBeNull();
    }

    [AvaloniaTest]
    public void Yes_ShouldInstallTheNewVersion_AndTellHowFarItIs()
    {
        // Arrange
        TaskCompletionSource download = new();
        _updater.Download = download.Task;
        UpdateViewModel sut = new(_updater);
        sut.ShowCommand.Execute(null);

        // Act & Assert
        sut.InstallCommand.Execute(null);
        sut.InstallCommand.Execute(null);
        _updater.Installs.ShouldBe(1);
        _updater.Installed.ShouldBe(new Version(1, 2, 0));
        sut.IsBusy.ShouldBeTrue();
        sut.IsAsking.ShouldBeFalse();

        _updater.Progress!.Report(45);
        Dispatcher.UIThread.RunJobs();
        sut.Status.ShouldBe("Downloading: 45%");

        _updater.Progress.Report(100);
        Dispatcher.UIThread.RunJobs();
        sut.Status.ShouldBe("Installing...");

        download.SetResult();
        Dispatcher.UIThread.RunJobs();
        sut.IsBusy.ShouldBeFalse();
        sut.IsShown.ShouldBeFalse();
    }

    [AvaloniaTest]
    public void Yes_ShouldTellWhatWentWrong_AndAllowAnotherTry()
    {
        // Arrange
        _updater.Download = Task.FromException(new IOException("No internet."));
        UpdateViewModel sut = new(_updater);
        sut.ShowCommand.Execute(null);

        // Act
        sut.InstallCommand.Execute(null);

        // Assert
        sut.HasProblem.ShouldBeTrue();
        sut.IsBusy.ShouldBeFalse();
        sut.IsShown.ShouldBeTrue();
        sut.Text.ShouldBe("No internet.");

        sut.ShowCommand.Execute(null);
        sut.HasProblem.ShouldBeFalse();
        sut.IsAsking.ShouldBeTrue();
    }

    [AvaloniaTest]
    [TestCase(540, 620)]
    [TestCase(620, 540)]
    public void EveryState_ShouldFit(int width, int height)
    {
        // Arrange
        TaskCompletionSource download = new();
        _updater.Download = download.Task;
        _updater.Latest = new Version(10, 10, 10);
        AppUpdater.Current = _updater;
        TestSetup.BindingProblems.Clear();
        using MainViewModel main = new();
        Window window = new() { Width = width, Height = height, Content = new MainView { DataContext = main } };
        window.Show();

        // Act & Assert
        Check("not connected");
        EmulatorLinkEventHub.SignalEmulatorInvalidRomDetected();
        Check("wrong game");
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        Check("connected");
        main.Update.ShowCommand.Execute(null);
        Check("question");
        main.Update.InstallCommand.Execute(null);
        _updater.Progress!.Report(45);
        Check("download");
        download.SetException(new IOException("The update could not be downloaded. Check your internet connection and free space, and try again."));
        Check("problem");
        TestSetup.BindingProblems.ShouldBeEmpty();
        window.Close();

        void Check(string name)
        {
            Dispatcher.UIThread.RunJobs();
            LayoutCheck.FindProblems(window).ShouldBeEmpty(name);
        }
    }

    private sealed class FakeUpdater : AppUpdater
    {
        public Version? Latest { get; set; } = new(1, 2, 0);

        public Task Download { get; set; } = Task.CompletedTask;

        public int Installs { get; private set; }

        public Version? Installed { get; private set; }

        public IProgress<int>? Progress { get; private set; }

        public override Task<Version?> FindLatestVersion() => Task.FromResult(Latest);

        public override Task Install(Version version, IProgress<int> progress)
        {
            Installs++;
            Installed = version;
            Progress = progress;

            return Download;
        }
    }
}