using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Main;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shared.Services.Events;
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

    [Test]
    public void Clock_ShouldSlideAway_WhenTheConnectionIsLost()
    {
        // Arrange
        UiThread.WaitUntil(() => _sut.ClockOffset == 0, "the clock has slid into view");
        List<double> offsets = [];
        _sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.ClockOffset))
            {
                offsets.Add(_sut.ClockOffset);
            }
        };

        // Act
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Assert
        _sut.ClockIsVisible.ShouldBeFalse();
        UiThread.TryWaitUntil(() => _sut.ClockOffset == 220, timeoutSeconds: 4).ShouldBeTrue();
        offsets.ShouldBeInOrder();
        offsets.Count.ShouldBeGreaterThan(10);
        offsets.ShouldAllBe(offset => offset >= 0 && offset <= 220);

        // Act & Assert
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        _sut.ClockIsVisible.ShouldBeTrue();
        UiThread.TryWaitUntil(() => _sut.ClockOffset == 0, timeoutSeconds: 4).ShouldBeTrue();
    }

    [Test]
    public void ClockTime_ShouldTellTheViewToTurnTheClock_WhenItChanges()
    {
        // Act & Assert
        foreach ((string time, double angle) in new[] { ("06:30", -90d), ("12:00", -180d), ("nothing", 0d) })
        {
            _sut.ShouldTellEveryChange(() => _sut.ClockTime = time);
            _sut.ClockRotationAngle.ShouldBe(angle);
        }
    }

    [Test]
    public void PrepareDigiRadar_ShouldMakeThePageThatTheMenuOpens_WithoutShowingIt()
    {
        // Act
        _sut.PrepareDigiRadar();

        // Assert
        _sut.CurrentSelectedMainWindowContent.GetType().Name.ShouldBe("EvolutionCalculatorUserControl");
        DigiRadarViewModel prepared = _sut.AreaOverviewPaneViewModelComponent.DigiRadar.ShouldNotBeNull();
        prepared.IsShown.ShouldBeFalse();
        (_sut.CurrentSelectedMainWindowContent.DataContext as IDisposable)?.Dispose();
        _sut.LeftPaneViewModelComponent.ShowDigiRadarCommand.Execute(null);
        _sut.CurrentSelectedMainWindowContent.DataContext.ShouldBeSameAs(prepared);
    }
}