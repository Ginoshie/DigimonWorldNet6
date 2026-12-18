using NAudio.Wave;

namespace Frontend.WPF.Tests.MusicPlayer;

public sealed class FakeSoundOutput : IWavePlayer
{
    public static FakeSoundOutput Instance { get; } = new();

    public event EventHandler<StoppedEventArgs>? PlaybackStopped;

    public float Volume { get; set; } = 1;

    public PlaybackState PlaybackState { get; private set; } = PlaybackState.Stopped;

    public WaveFormat OutputWaveFormat { get; private set; } = new();

    public void Init(IWaveProvider waveProvider) => OutputWaveFormat = waveProvider.WaveFormat;

    public void Play() => PlaybackState = PlaybackState.Playing;

    public void Pause() => PlaybackState = PlaybackState.Paused;

    public void Stop() => PlaybackState = PlaybackState.Stopped;

    public void FinishTrack()
    {
        Stop();
        PlaybackStopped?.Invoke(this, new StoppedEventArgs());
    }

    public void Dispose()
    {
    }
}