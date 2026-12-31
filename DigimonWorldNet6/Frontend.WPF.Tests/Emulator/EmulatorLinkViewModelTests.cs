using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EmulatorLink;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class EmulatorLinkViewModelTests : ConnectedEmulatorTestBase
{
    private EmulatorLinkViewModel _sut = null!;

    [SetUp]
    public void SetUp() => _sut = new EmulatorLinkViewModel();

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
    }

    [TestCase((short)-1, (short)49, false, false)]
    [TestCase((short)0, (short)50, true, true)]
    [TestCase((short)100, (short)0, true, false)]
    public void Mood_ShouldFollowTheGame_WhenItChanges(short happiness, short discipline, bool isHappy, bool isDisciplined)
    {
        // Arrange: the opposite first, so there is something to follow.
        SetMood((short)(isHappy ? -50 : 50), (short)(isDisciplined ? 0 : 100));
        UiThread.WaitUntil(() => _sut.IsHappy == !isHappy && _sut.IsDisciplined == !isDisciplined, "the opposite is shown");

        // Act
        SetMood(happiness, discipline);

        // Assert
        UiThread.TryWaitUntil(() => _sut.IsHappy == isHappy && _sut.IsDisciplined == isDisciplined, timeoutSeconds: 4).ShouldBeTrue();
        _sut.EmulatorConnected.ShouldBeTrue();
    }

    [Test]
    public void Mood_ShouldStayTheSame_WhileSyncIsManualOrTheGameIsClosed()
    {
        // Arrange
        SetMood(50, 100);
        UiThread.WaitUntil(() => _sut.IsHappy && _sut.IsDisciplined, "the mood is good");

        // Act & Assert
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Manual);
        SetMood(-50, 0);
        UiThread.TryWaitUntil(() => !_sut.IsHappy || !_sut.IsDisciplined, timeoutSeconds: 2).ShouldBeFalse();

        EmulatorLinkEventHub.SignalEmulatorConnected(false);
        _sut.EmulatorConnected.ShouldBeFalse();
        UserConfigurationManager.SetEmulatorLinkSyncMode(EmulatorLinkSyncMode.Auto);
        UiThread.TryWaitUntil(() => !_sut.IsHappy || !_sut.IsDisciplined, timeoutSeconds: 2).ShouldBeFalse();

        EmulatorLinkEventHub.SignalEmulatorConnected(true);
        UiThread.TryWaitUntil(() => !_sut.IsHappy && !_sut.IsDisciplined, timeoutSeconds: 4).ShouldBeTrue();
    }

    private static void SetMood(short happiness, short discipline) => (Reader.ConditionStats.Happiness, Reader.ConditionStats.Discipline) = (happiness, discipline);
}