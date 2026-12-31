using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reflection;
using DigimonWorld.Frontend.WPF.Windows.MusicPlayer;
using NAudio.Wave;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services.Events;
using Shouldly;
using Player = DigimonWorld.Frontend.WPF.Services.MusicPlayer;

namespace Frontend.WPF.Tests.MusicPlayer;

[TestFixture]
public sealed class MusicPlayerTests
{
    private static readonly FakeSoundOutput _output = FakeSoundOutput.Instance;

    private static string CurrentSong => Player.CurrentSongTitleObservable.FirstAsync().Wait();

    [SetUp]
    public void SetUp()
    {
        Player.SetShuffleMode(ShuffleMode.Chronological);
        Player.SetRepeatMode(RepeatMode.All);
        Player.Volume = 0.5f;

        _output.Stop();
        Player.PlayPause();
    }

    [Test]
    public void PlayPause_ShouldPauseAndResume_WhenPressedTwice()
    {
        // Act & Assert
        Player.PlayPause();
        Player.PlayMode.ShouldBe(PlayMode.Paused);
        _output.PlaybackState.ShouldBe(PlaybackState.Paused);

        Player.PlayPause();
        Player.PlayMode.ShouldBe(PlayMode.Playing);
        _output.PlaybackState.ShouldBe(PlaybackState.Playing);
    }

    [Test]
    public void NextAndPreviousSong_ShouldReturnToSameSong_WhenUsedAfterEachOther()
    {
        // Arrange
        string start = CurrentSong;

        // Act & Assert
        Player.NextSong();
        CurrentSong.ShouldNotBe(start);

        Player.PreviousSong();
        CurrentSong.ShouldBe(start);
        _output.PlaybackState.ShouldBe(PlaybackState.Playing);
    }

    [TestCase(RepeatMode.Single, true)]
    [TestCase(RepeatMode.All, false)]
    public void FinishedTrack_ShouldRepeatOrAdvance_DependingOnRepeatMode(RepeatMode repeatMode, bool expectSameSong)
    {
        // Arrange
        Player.SetRepeatMode(repeatMode);
        string start = CurrentSong;

        // Act
        _output.FinishTrack();

        // Assert
        (CurrentSong == start).ShouldBe(expectSameSong);
        _output.PlaybackState.ShouldBe(PlaybackState.Playing);
    }

    [Test]
    public void UnMute_ShouldRestoreVolume_WhenMutedBefore()
    {
        // Act & Assert
        Player.Mute();
        Player.Volume.ShouldBe(0);

        Player.UnMute();
        Player.Volume.ShouldBe(0.5f);
    }

    [Test]
    public void NextSong_ShouldKeepPlayModeInSyncWithSound_WhenPaused()
    {
        // Arrange
        Player.PlayPause();

        // Act
        Player.NextSong();

        // Assert
        (Player.PlayMode == PlayMode.Playing).ShouldBe(_output.PlaybackState == PlaybackState.Playing);
    }

    [Test]
    public void NextSong_ShouldNeverRepeatCurrentSong_WhenShuffling()
    {
        // Arrange - with two songs a repeat is practically certain within 30 tries
        List<string> playlist = (List<string>)typeof(Player).GetField("_activePlaylist", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        string[] allSongs = playlist.ToArray();
        playlist.RemoveRange(2, playlist.Count - 2);
        typeof(Player).GetField("_currentTrackIndex", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, 0);

        try
        {
            Player.NextSong();
            Player.SetShuffleMode(ShuffleMode.Shuffle);

            for (int i = 0; i < 30; i++)
            {
                string previous = CurrentSong;

                // Act
                Player.NextSong();

                // Assert
                CurrentSong.ShouldNotBe(previous);
            }
        } finally
        {
            playlist.Clear();
            playlist.AddRange(allSongs);
        }
    }

    [Test]
    public void ViewModelMuteEnabled_ShouldBeFalse_WhenSoundIsOn()
    {
        // Act
        using MusicPlayerViewModel sut = new(null!);

        // Assert
        sut.MuteEnabled.ShouldBeFalse();
    }

    [Test]
    public void ViewModelVolume_ShouldBeAppliedToPlayer_WhenSetToOnePercentAtFullVolume()
    {
        // Arrange
        Player.Volume = 1;
        using MusicPlayerViewModel sut = new(null!);

        // Act
        sut.Volume = 1;

        // Assert
        Player.Volume.ShouldBe(0.01f);
    }

    [Test]
    public void ViewModelVolume_ShouldStayWhereSliderIsPut_ForEveryPercentage()
    {
        // Arrange
        using MusicPlayerViewModel sut = new(null!);

        for (int percentage = 0; percentage <= 100; percentage++)
        {
            // Act
            sut.Volume = percentage;

            // Assert
            sut.Volume.ShouldBe(percentage);
        }
    }

    [Test]
    public void ViewModel_ShouldMirrorPlayer_WhenModesAndVolumeChange()
    {
        // Arrange
        using MusicPlayerViewModel sut = new(null!);

        // Act
        sut.ToggleShuffleCommand.Execute(null);
        sut.ToggleRepeatSingleSongCommand.Execute(null);
        sut.Volume = 30;

        // Assert
        sut.ShuffleEnabled.ShouldBeTrue();
        Player.ShuffleMode.ShouldBe(ShuffleMode.Shuffle);
        sut.RepeatSingleSongEnabled.ShouldBeTrue();
        Player.RepeatMode.ShouldBe(RepeatMode.Single);
        sut.Volume.ShouldBe(30);
        sut.CurrentSongTitle.ShouldBe(CurrentSong);
    }

    [TestCase(MusicPlayerOnCloseAction.Pause, PlayMode.Paused)]
    [TestCase(MusicPlayerOnCloseAction.Nothing, PlayMode.Playing)]
    public void ClosingTheWindow_ShouldPauseTheMusic_OnlyWhenTheUserWantsThat(MusicPlayerOnCloseAction action, PlayMode expected)
    {
        // Arrange
        MusicPlayerConfig config = (MusicPlayerConfig)typeof(Player).GetField("_musicPlayerConfig", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        MusicPlayerOnCloseAction original = config.OnCloseAction;
        config.OnCloseAction = action;

        try
        {
            // Act
            MusicPlayerEventHub.SignalMusicPlayerClosed();

            // Assert
            Player.PlayMode.ShouldBe(expected);
        } finally
        {
            config.OnCloseAction = original;
        }
    }

    [Test]
    public void Mute_ShouldKeepTheVolumeOfBefore_WhenItIsAlreadyMuted()
    {
        // Act
        Player.Mute();
        Player.Mute();
        Player.UnMute();

        // Assert
        Player.Volume.ShouldBe(0.5f);
    }

    [Test]
    public void SetVolume_ShouldWaitForTheSound_WhenItIsMuted()
    {
        // Act & Assert
        Player.SetVolume(70, MuteMode.Mute);
        Player.Volume.ShouldBe(0);

        Player.UnMute();
        Player.Volume.ShouldBe(0.7f);

        Player.SetVolume(30, MuteMode.Unmuted);
        Player.Volume.ShouldBe(0.3f);
    }

    [Test]
    public void FinishedTrack_ShouldStayStill_WhenTheMusicIsPaused()
    {
        // Arrange
        Player.PlayPause();
        string start = CurrentSong;

        // Act
        _output.FinishTrack();

        // Assert
        CurrentSong.ShouldBe(start);
        _output.PlaybackState.ShouldBe(PlaybackState.Stopped);
    }

    [Test]
    public void NextSong_ShouldPlayEverySongOnce_WhenTheyArePlayedInOrder()
    {
        // Arrange
        Player.SetShuffleMode(ShuffleMode.Chronological);
        string title = "";
        using IDisposable subscription = Player.CurrentSongTitleObservable.Subscribe(current => title = current);
        string first = title;
        List<string> songs = [];

        // Act
        do
        {
            songs.Add(title);
            Player.NextSong();
        } while (title != first && songs.Count < 100);

        // Assert
        songs.ShouldBeUnique();
        songs.Count.ShouldBe(Directory.GetFiles(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Music")).Count(file => file.EndsWith(".mp3") || file.EndsWith(".wav")));
        Player.PreviousSong();
        title.ShouldBe(songs[^1]);
        Player.NextSong();
        title.ShouldBe(first);
    }

    [Test]
    public void Songs_ShouldBeRandomInBothDirections_WhenShuffling()
    {
        // Arrange
        List<string> songs = (List<string>)typeof(Player).GetField("_activePlaylist", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        FieldInfo current = typeof(Player).GetField("_currentTrackIndex", BindingFlags.NonPublic | BindingFlags.Static)!;
        songs.Count.ShouldBeGreaterThan(5);
        Player.SetShuffleMode(ShuffleMode.Shuffle);

        foreach (Action change in new[] { Player.NextSong, Player.PreviousSong })
        {
            HashSet<int> steps = [];

            for (int press = 0; press < 30; press++)
            {
                int before = (int)current.GetValue(null)!;

                // Act
                change();
                steps.Add(((int)current.GetValue(null)! - before + songs.Count) % songs.Count);
            }

            // Assert: with a fixed step there is only one.
            steps.Count.ShouldBeGreaterThan(3);
            steps.ShouldNotContain(0);
        }
    }

    [Test]
    public void Events_ShouldTellWhatHappened_WhenTheButtonsArePressed()
    {
        // Arrange
        const string LEOMON = "Leomon";
        List<string> events = [];
        using CompositeDisposable subscriptions = new(
            MusicPlayerEventHub.PreviousSongStartedObservable.Subscribe(_ => events.Add("previous")),
            MusicPlayerEventHub.NextSongStartedObservable.Subscribe(_ => events.Add("next")),
            MusicPlayerEventHub.PlayModeChangedObservable.Subscribe(mode => events.Add(mode.ToString())));
        events.Clear();

        // Act & Assert: Giromon has a text of its own for the theme of Leomon.
        for (int song = 0; song < 3; song++)
        {
            Player.NextSong();
            string next = CurrentSong;
            Player.PreviousSong();
            string previous = CurrentSong;
            events.ShouldBe(new[] { (next, "next"), (previous, "previous") }.Where(change => !change.Item1.Contains(LEOMON)).Select(change => change.Item2));
            Player.NextSong();
            events.Clear();
        }

        Player.PlayPause();
        Player.PlayPause();
        events.ShouldBe([nameof(PlayMode.Paused), nameof(PlayMode.Playing)]);
    }
}