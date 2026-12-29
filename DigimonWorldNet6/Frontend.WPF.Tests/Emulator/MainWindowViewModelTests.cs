using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class MainWindowViewModelTests : ConnectedEmulatorTestBase
{
    private const int HOUR = 0x00134EBC;
    private const int MINUTE = 0x00134EBE;

    private MainWindowViewModel _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new MainWindowViewModel(new Window());

    [TearDown]
    public void TearDown()
    {
        _sut.LeftPaneViewModelComponent.Dispose();
        _sut.BottomPaneViewModelComponent.Dispose();
        _sut.AreaOverviewPaneViewModelComponent.Dispose();
        _sut.RightPaneViewModelComponent.Dispose();
        (_sut.CurrentSelectedMainWindowContent.DataContext as IDisposable)?.Dispose();
        _sut.Dispose();
    }

    [Test]
    public void Clock_ShouldShowAndFollowGameTime_WhenConnected()
    {
        // Act
        Emulator.WriteInt16(HOUR, 18);
        Emulator.WriteInt16(MINUTE, 5);

        // Assert
        UiThread.WaitUntil(() => _sut.ClockTime == "18:05", "the clock shows the game time");
        _sut.ClockIsVisible.ShouldBeTrue();
        _sut.ClockRotationAngle.ShouldBe(-270);
        UiThread.WaitUntil(() => _sut.ClockOffset == 0, "the clock has slid into view");
    }

    [Test]
    public void Navigation_ShouldChangeMainContent_WhenMenuItemIsChosen()
    {
        // Arrange
        _sut.CurrentSelectedMainWindowContent.GetType().Name.ShouldBe("EvolutionCalculatorUserControl");
        (_sut.CurrentSelectedMainWindowContent.DataContext as IDisposable)?.Dispose();

        // Act
        _sut.LeftPaneViewModelComponent.ShowDigiWikiCommand.Execute(null);

        // Assert
        _sut.CurrentSelectedMainWindowContent.GetType().Name.ShouldBe("DigiWikiUserControl");
    }
}