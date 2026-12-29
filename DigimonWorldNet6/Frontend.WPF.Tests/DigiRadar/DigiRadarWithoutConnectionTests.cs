using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
public sealed class DigiRadarWithoutConnectionTests
{
    [Test]
    public void Andromon_ShouldTellWhatToDo_WhenThereIsNoConnection()
    {
        // Arrange
        SynchronizationContext.SetSynchronizationContext(new SynchronizationContext());

        // Act
        using DigiRadarViewModel sut = new();
        SynchronizationContext.SetSynchronizationContext(null);

        // Assert
        sut.Andromon.IsShown.ShouldBeTrue();
        sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.DIGI_RADAR_NOT_CONNECTED_TEXT);
        (sut.Title, sut.Message).ShouldBe((string.Empty, string.Empty));
    }
}