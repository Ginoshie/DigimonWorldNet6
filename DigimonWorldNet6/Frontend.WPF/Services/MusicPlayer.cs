using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using NAudio.Wave;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services;
using Shared.Services.Events;

namespace DigimonWorld.Frontend.WPF.Services;

public static class MusicPlayer
{
    private const string LEOMON_SONG_TITLE = "19) Leomon";

    private static readonly IWavePlayer _soundOut;
    private static readonly CompositeDisposable _compositeDisposable;

    private static readonly BehaviorSubject<string> _currentSongTitleSubject = new(string.Empty);
    private static readonly BehaviorSubject<double> _currentPositionSubject = new(0);
    private static readonly BehaviorSubject<double> _songLengthSubject = new(0);

    private static readonly IObservable<long> _intervalObservable = Observable.Interval(TimeSpan.FromMilliseconds(100));

    private static readonly List<string> _activePlaylist = [];

    private static IDisposable? _currentPositionSubscription;

    private static WaveStream? _currentWaveSource;

    private static MusicPlayerConfig _musicPlayerConfig = null!;

    private static int _currentTrackIndex;
    private static float _volumeBeforeMute;
    private static string? _currentSongTitle;

    public static readonly IObservable<string> CurrentSongTitleObservable = _currentSongTitleSubject.AsObservable();
    public static readonly IObservable<double> CurrentPositionObservable = _currentPositionSubject.AsObservable();
    public static readonly IObservable<double> SongLengthObservable = _songLengthSubject.AsObservable();

    static MusicPlayer()
    {
        _soundOut = SoundOutputFactory.Create();

        _compositeDisposable = new CompositeDisposable(_soundOut,
            _currentSongTitleSubject,
            _currentPositionSubject,
            _songLengthSubject,
            MusicPlayerEventHub.MusicPlayerClosedObservable.Subscribe(_ => OnMusicPlayerClosed())
        );

        LoadMusicResources();

        LoadCurrentTrack();

        LoadConfig(UserConfigurationManager.CurrentMusicPlayerConfig.FirstAsync().Wait());
        
        _soundOut.PlaybackStopped += OnPlaybackStopped;

        CurrentSongTitleObservable.Subscribe(OnLeomonSongStarted);
    }

    public static PlayMode PlayMode { get; private set; } = PlayMode.Stopped;

    public static float Volume
    {
        get => _soundOut.Volume;
        set
        {
            if (Math.Abs(_soundOut.Volume - value) < 0.001)
            {
                return;
            }

            _soundOut.Volume = value;
            
            MusicPlayerEventHub.SignalVolumeChanged(value);

            MusicPlayerEventHub.SignalMuteMode(value == 0 ? MuteMode.Mute : MuteMode.Unmuted);
        }
    }

    public static ShuffleMode ShuffleMode { get; private set; }

    public static RepeatMode RepeatMode { get; private set; }

    public static void SetShuffleMode(ShuffleMode shuffleMode)
    {
        ShuffleMode = shuffleMode;

        MusicPlayerEventHub.SignalShuffleMode(shuffleMode);
    }

    public static void PreviousSong()
    {
        int trackIndexIncrease = ShuffleMode == ShuffleMode.Shuffle ? new Random().Next(1, _activePlaylist.Count) : 1;

        _currentTrackIndex = (_currentTrackIndex - trackIndexIncrease + _activePlaylist.Count) % _activePlaylist.Count;

        LoadCurrentTrack();

        if (PlayMode == PlayMode.Stopped)
        {
            return;
        }

        _soundOut.Play();
        PlayMode = PlayMode.Playing;

        if (_currentSongTitle == LEOMON_SONG_TITLE)
        {
            return;
        }

        MusicPlayerEventHub.SignalPreviousSongStarted();
    }

    public static void PlayPause()
    {
        switch (_soundOut.PlaybackState)
        {
            case PlaybackState.Stopped:
                StartPlaying();
                break;
            case PlaybackState.Paused:
                Unpause();
                break;
            case PlaybackState.Playing:
                Pause();
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        MusicPlayerEventHub.SignalPlayModeChanged(PlayMode);
    }

    public static void NextSong()
    {
        int trackIndexIncrease = ShuffleMode == ShuffleMode.Shuffle ? new Random().Next(1, _activePlaylist.Count) : 1;

        _currentTrackIndex = (_currentTrackIndex + trackIndexIncrease) % _activePlaylist.Count;

        LoadCurrentTrack();

        if (PlayMode == PlayMode.Stopped)
        {
            return;
        }

        _soundOut.Play();
        PlayMode = PlayMode.Playing;

        if (_currentSongTitle == LEOMON_SONG_TITLE)
        {
            return;
        }

        MusicPlayerEventHub.SignalNextSongStarted();
    }

    public static void SetRepeatMode(RepeatMode repeatMode)
    {
        RepeatMode = repeatMode;

        MusicPlayerEventHub.SignalRepeatMode(RepeatMode);
    }

    /// <summary>While muted, the volume counts from the moment the sound is turned on again.</summary>
    public static void SetVolume(int volume, MuteMode muteMode)
    {
        _volumeBeforeMute = volume / 100f;

        Volume = muteMode == MuteMode.Mute ? 0 : _volumeBeforeMute;
    }

    public static void Mute()
    {
        if (Volume == 0)
        {
            return;
        }

        _volumeBeforeMute = _soundOut.Volume;

        Volume = 0;
    }

    public static void UnMute()
    {
        if (_volumeBeforeMute == 0)
        {
            return;
        }

        Volume = _volumeBeforeMute;
    }

    private static void OnMusicPlayerClosed()
    {
        switch (_musicPlayerConfig.OnCloseAction)
        {
            case MusicPlayerOnCloseAction.Pause:
                Pause();
                break;
            case MusicPlayerOnCloseAction.Nothing:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private static void LoadMusicResources()
    {
        string musicDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Music");

        if (!Directory.Exists(musicDirectory))
        {
            throw new DirectoryNotFoundException($"The music directory '{musicDirectory}' does not exist.");
        }

        List<string> fileNames = Directory.GetFiles(musicDirectory)
            .Where(file => file.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            .Order()
            .ToList();

        if (fileNames.Count == 0)
        {
            throw new Exception("No music files found in the directory.");
        }

        _activePlaylist.AddRange(fileNames);
    }


    private static void LoadCurrentTrack()
    {
        if (_currentPositionSubscription != null)
        {
            _currentPositionSubscription.Dispose();

            _compositeDisposable.Remove(_currentPositionSubscription);
        }

        if (_soundOut.PlaybackState != PlaybackState.Stopped)
        {
            _soundOut.Stop();
        }

        if (_currentWaveSource != null)
        {
            _compositeDisposable.Remove(_currentWaveSource);

            _currentWaveSource.Dispose();
        }

        if (_currentTrackIndex < 0 || _currentTrackIndex >= _activePlaylist.Count)
        {
            throw new IndexOutOfRangeException($"Current track index {_currentTrackIndex} is out of range.");
        }

        string resourceName = _activePlaylist[_currentTrackIndex];

        string outputDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Frontend.WPF", "Music");

        string filePath = Path.Combine(outputDirectory, resourceName);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Could not find track at path {filePath}");
        }

        _currentWaveSource = new AudioFileReader(filePath);

        _songLengthSubject.OnNext(_currentWaveSource.TotalTime.TotalSeconds);

        float currentVolume = _soundOut.Volume;

        _soundOut.Init(_currentWaveSource);

        Volume = currentVolume;

        WaveStream localWaveSource = _currentWaveSource;
        _currentPositionSubscription = _intervalObservable.Subscribe(_ =>
        {
            try
            {
                if (localWaveSource.CanRead)
                {
                    _currentPositionSubject.OnNext(localWaveSource.CurrentTime.TotalSeconds);
                }
            }
            catch (ObjectDisposedException)
            {
                // Stream was disposed between check and access during rapid track change — safe to ignore
            }
        });

        _compositeDisposable.Add(_currentPositionSubscription);

        _currentSongTitle = Path.GetFileNameWithoutExtension(filePath);
        _currentSongTitleSubject.OnNext(_currentSongTitle);
    }

    private static void LoadConfig(MusicPlayerConfig musicPlayerConfig)
    {
        _musicPlayerConfig = musicPlayerConfig;

        SetShuffleMode(musicPlayerConfig.ShuffleMode);

        SetRepeatMode(musicPlayerConfig.RepeatMode);

        SetVolume(musicPlayerConfig.Volume, musicPlayerConfig.MuteMode);
    }

    private static void PlayCurrentTrack()
    {
        LoadCurrentTrack();

        _soundOut.Play();
    }

    private static void StartPlaying()
    {
        PlayCurrentTrack();

        PlayMode = PlayMode.Playing;
    }

    private static void Unpause()
    {
        _soundOut.Play();

        PlayMode = PlayMode.Playing;
    }

    private static void Pause()
    {
        _soundOut.Pause();

        PlayMode = PlayMode.Paused;
    }

    private static void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (_soundOut.PlaybackState != PlaybackState.Stopped || PlayMode == PlayMode.Paused)
        {
            return;
        }

        if (RepeatMode == RepeatMode.All)
        {
            int trackIndexIncrease = ShuffleMode == ShuffleMode.Shuffle ? new Random().Next(1, _activePlaylist.Count) : 1;

            _currentTrackIndex = (_currentTrackIndex + trackIndexIncrease) % _activePlaylist.Count;
        }

        PlayCurrentTrack();
    }

    private static void OnLeomonSongStarted(string songTitle)
    {
        if (songTitle == LEOMON_SONG_TITLE)
        {
            MusicPlayerEventHub.SignalLeomonsThemeStarted();
        }
    }

    public static void Dispose()
    {
        _soundOut.PlaybackStopped -= OnPlaybackStopped;

        _compositeDisposable.Dispose();
    }
}