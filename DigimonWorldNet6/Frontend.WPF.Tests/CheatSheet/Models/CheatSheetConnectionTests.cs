using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.CheatSheet.Models;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class CheatSheetConnectionTests
{
    [SetUp]
    public void SetUp() => UiThread.Initialize();

    [TearDown]
    public void TearDown()
    {
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void IsConnected_ShouldBeFalse_WhenEmulatorIsNotConnected()
    {
        // Arrange
        EmulatorLinkEventHub.SignalEmulatorConnected(false);

        // Act
        using CheatSheetViewModel sut = new();
        UiThread.ProcessQueue();

        // Assert
        sut.IsConnected.ShouldBeFalse();
    }

    [Test]
    public void IsConnected_ShouldFollowTheConnection_WhenEmulatorConnectsAndDisconnects()
    {
        // Arrange
        using CheatSheetViewModel sut = new();

        // Act
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        UiThread.ProcessQueue();
        bool whileConnected = sut.IsConnected;
        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        UiThread.ProcessQueue();

        // Assert
        whileConnected.ShouldBeTrue();
        sut.IsConnected.ShouldBeFalse();
    }
}
