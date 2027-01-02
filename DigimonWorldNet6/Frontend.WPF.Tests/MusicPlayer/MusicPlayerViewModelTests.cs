using System.Reflection;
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

    [Test]
    public void SongLength_ShouldBeShownAsMinutesAndSeconds_WhenAnotherSongStarts()
    {
        // Arrange: start at the first song, because most of the others are as long as the next one.
        List<string> songs = (List<string>)typeof(Player).GetField("_activePlaylist", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        typeof(Player).GetField("_currentTrackIndex", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, songs.Count - 1);
        Player.SetShuffleMode(ShuffleMode.Chronological);
        _sut.NextSongCommand.Execute(null);
        double first = _sut.SongLength;

        // Act
        _sut.NextSongCommand.Execute(null);

        // Assert
        _sut.SongLength.ShouldNotBe(first);
        int seconds = (int)_sut.SongLength;
        seconds.ShouldBeGreaterThan(0);
        _sut.SongLengthString.ShouldBe($"{seconds / 60:00}:{seconds % 60:00}");
    }

    [Test]
    public void Commands_ShouldShowEveryChange_WhenTheyArePressed()
    {
        // Act & Assert
        foreach (System.Windows.Input.ICommand command in new[] { _sut.NextSongCommand, _sut.ToggleMuteEnabledCommand, _sut.ToggleMuteEnabledCommand, _sut.PreviousSongCommand })
        {
            _sut.ShouldTellEveryChange(() => command.Execute(null));
        }

        _sut.ShouldTellEveryChange(() => _sut.CurrentPosition = 42);
        _sut.ShouldTellEveryChange(() => _sut.Volume = 30);
        Player.Volume.ShouldBe(0.3f, 0.001f);
    }

    [Test]
    public void ShuffleAndRepeat_ShouldChangeThePlayerAndTheButton_EachTimeTheyArePressed()
    {
        // Arrange
        bool isShuffled = Player.ShuffleMode == ShuffleMode.Shuffle;
        bool isRepeated = Player.RepeatMode == RepeatMode.Single;
        System.Windows.Input.ICommand shuffle = Find("Shuffle");
        System.Windows.Input.ICommand repeat = Find("RepeatSingleSong");

        for (int press = 0; press < 2; press++)
        {
            // Act
            _sut.ShouldTellEveryChange(() => shuffle.Execute(null));
            _sut.ShouldTellEveryChange(() => repeat.Execute(null));
            isShuffled = !isShuffled;
            isRepeated = !isRepeated;

            // Assert
            (_sut.ShuffleEnabled, _sut.RepeatSingleSongEnabled).ShouldBe((isShuffled, isRepeated));
            (Player.ShuffleMode == ShuffleMode.Shuffle, Player.RepeatMode == RepeatMode.Single).ShouldBe((isShuffled, isRepeated));
        }

        System.Windows.Input.ICommand Find(string name) => (System.Windows.Input.ICommand)typeof(MusicPlayerViewModel).GetProperties()
            .Single(property => property.PropertyType == typeof(System.Windows.Input.ICommand) && property.Name.Contains(name)).GetValue(_sut)!;
    }
}