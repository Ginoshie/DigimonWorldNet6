using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF.Windows.MusicPlayer;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;
using Player = DigimonWorld.Frontend.WPF.Services.MusicPlayer;

namespace Frontend.WPF.Tests.MusicPlayer;

[TestFixture]
public sealed class MusicPlayerViewModelTests
{
    private NarratorMode _originalMode;
    private MusicPlayerViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _originalMode = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode;
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        Player.Volume = 0.5f;
        _sut = new MusicPlayerViewModel(null!);
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        Player.Volume = 0.5f;
        UserConfigurationManager.SetNarratorMode(_originalMode);
    }

    private static IEnumerable<TestCaseData> Events()
    {
        yield return Event("opened", MusicPlayerEventHub.SignalMusicPlayerOpened, GiromonMusicPlayerNarratorText.IntroText);
        yield return Event("Leomon", MusicPlayerEventHub.SignalLeomonsThemeStarted, GiromonMusicPlayerNarratorText.LeomonsTheme);
        yield return Event("previous", MusicPlayerEventHub.SignalPreviousSongStarted, GiromonMusicPlayerNarratorText.PreviousSong);
        yield return Event("next", MusicPlayerEventHub.SignalNextSongStarted, GiromonMusicPlayerNarratorText.NextSong);
        yield return Event("play", () => MusicPlayerEventHub.SignalPlayModeChanged(PlayMode.Playing), GiromonMusicPlayerNarratorText.Play);
        yield return Event("pause", () => MusicPlayerEventHub.SignalPlayModeChanged(PlayMode.Paused), GiromonMusicPlayerNarratorText.Pause);
        yield return Event("shuffle", () => MusicPlayerEventHub.SignalShuffleMode(ShuffleMode.Shuffle), GiromonMusicPlayerNarratorText.ShuffleEnabled);
        yield return Event("in order", () => MusicPlayerEventHub.SignalShuffleMode(ShuffleMode.Chronological), GiromonMusicPlayerNarratorText.ShuffleDisabled);
        yield return Event("repeat one", () => MusicPlayerEventHub.SignalRepeatMode(RepeatMode.Single), GiromonMusicPlayerNarratorText.RepeatCurrent);
        yield return Event("repeat all", () => MusicPlayerEventHub.SignalRepeatMode(RepeatMode.All), GiromonMusicPlayerNarratorText.PlayAllSongs);
    }

    [TestCaseSource(nameof(Events))]
    public void GiromonText_ShouldFitTheEvent_WhenSomethingHappensInThePlayer(Action signal, string expected)
    {
        // Act
        signal();

        // Assert
        SpinWait.SpinUntil(() => _sut.GiromonText == expected, TimeSpan.FromSeconds(5));
        _sut.GiromonText.ShouldBe(expected);
    }

    [Test]
    public void ToggleMuteCommand_ShouldMuteAndRestoreTheVolume_WhenPressedTwice()
    {
        // Act & Assert
        _sut.ToggleMuteEnabledCommand.Execute(null);
        SpinWait.SpinUntil(() => _sut.GiromonText == GiromonMusicPlayerNarratorText.Mute, TimeSpan.FromSeconds(5));
        _sut.MuteEnabled.ShouldBeTrue();
        _sut.Volume.ShouldBe(0);
        _sut.GiromonText.ShouldBe(GiromonMusicPlayerNarratorText.Mute);

        _sut.ToggleMuteEnabledCommand.Execute(null);
        SpinWait.SpinUntil(() => _sut.GiromonText == GiromonMusicPlayerNarratorText.Unmute, TimeSpan.FromSeconds(5));
        _sut.MuteEnabled.ShouldBeFalse();
        _sut.Volume.ShouldBe(50);
        _sut.GiromonText.ShouldBe(GiromonMusicPlayerNarratorText.Unmute);
    }

    [Test]
    public void SongCommands_ShouldControlThePlayer_WhenPressed()
    {
        // Arrange
        string start = _sut.CurrentSongTitle;
        PlayMode playMode = Player.PlayMode;

        // Act & Assert
        _sut.PlayPauseCommand.Execute(null);
        Player.PlayMode.ShouldNotBe(playMode);

        _sut.NextSongCommand.Execute(null);
        _sut.CurrentSongTitle.ShouldNotBe(start);

        _sut.PreviousSongCommand.Execute(null);
        _sut.CurrentSongTitle.ShouldBe(start);
    }

    [Test]
    public void CurrentPosition_ShouldBeShownAsMinutesAndSeconds()
    {
        // Act
        _sut.CurrentPosition = 83;

        // Assert
        _sut.CurrentPositionString.ShouldBe("01:23");
    }

    private static TestCaseData Event(string name, Action signal, string expected) => new TestCaseData(signal, expected).SetArgDisplayNames(name);
}