using System.Diagnostics;
using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig.Dialogs;
using DigimonWorld.Frontend.WPF.Windows.GeneralConfig.Utility;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.GeneralConfig;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class EmulatorProcessPickerViewModelTests
{
    private EmulatorProcessPickerViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _sut = new EmulatorProcessPickerViewModel(new Window());
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void LoadProcesses_ShouldRemoveProcessesWithoutWindow_WhenTheyAreStillListed()
    {
        // Arrange - the test host itself has no window
        ProcessItemViewModel stale = new(Process.GetCurrentProcess());
        _sut.Processes.Add(stale);

        // Act
        _sut.LoadProcesses();

        // Assert
        _sut.Processes.ShouldNotContain(stale);
        _sut.Processes.Select(process => process.Process.Id).ShouldBeUnique();
    }

    [Test]
    public void Attach_ShouldKeepRefreshingList_WhenNothingIsSelected()
    {
        // Arrange
        _sut.AttachEmulatorProcessCommand.Execute(null);
        ProcessItemViewModel stale = new(Process.GetCurrentProcess());

        // Act
        _sut.Processes.Add(stale);

        // Assert
        UiThread.TryWaitUntil(() => !_sut.Processes.Contains(stale), timeoutSeconds: 3).ShouldBeTrue();
    }

    [Test]
    public void GetIcon_ShouldReturnIconOrNull_InsteadOfThrowing()
    {
        // Arrange
        using Process own = Process.GetCurrentProcess();
        using Process system = Process.GetProcessById(4);

        // Act & Assert
        ProcessIconHelper.GetIcon(own).ShouldNotBeNull();
        ProcessIconHelper.GetIcon(system).ShouldBeNull();
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Commands_ShouldCloseTheWindowAndStopRefreshing_WhenTheUserChooses(bool attaches)
    {
        // Arrange
        Window window = new() { Left = -8000, Top = 0, Width = 100, Height = 100, WindowStartupLocation = WindowStartupLocation.Manual, ShowInTaskbar = false, ShowActivated = false };
        using EmulatorProcessPickerViewModel sut = new(window);
        ProcessItemViewModel own = new(Process.GetCurrentProcess());
        window.Loaded += (_, _) =>
        {
            sut.SelectedProcess = own;
            (attaches ? sut.AttachEmulatorProcessCommand : sut.CancelCommand).Execute(null);
        };

        // Act
        bool? result = window.ShowDialog();

        // Assert
        result.ShouldBe(attaches);
        sut.Processes.Add(own);
        UiThread.TryWaitUntil(() => !sut.Processes.Contains(own), timeoutSeconds: 2).ShouldBeFalse();
    }
}