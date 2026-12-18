using System.Reactive.Linq;
using System.Reflection;
using DigimonWorld.Frontend.WPF.Windows.MusicPlayer;
using NAudio.Wave;
using NUnit.Framework;
using Shared.Enums;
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
}