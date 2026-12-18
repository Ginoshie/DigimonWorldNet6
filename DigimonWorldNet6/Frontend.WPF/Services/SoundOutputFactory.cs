using System;
using NAudio.Wave;

namespace DigimonWorld.Frontend.WPF.Services;

/// <summary>
/// Creates the audio output for music and sound effects. Tests replace it, so they need no audio device and make no sound.
/// </summary>
internal static class SoundOutputFactory
{
    internal static Func<IWavePlayer> Create { get; set; } = () => new WaveOutEvent();
}