using System.Diagnostics;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Text.Json;
using Shared.Configuration;
using Shared.Enums;
using Shared.Services.Events;

namespace Shared.Services;

public static class UserConfigurationManager
{
    private static readonly UserConfiguration _userConfiguration;
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new() { WriteIndented = true };

    private static readonly BehaviorSubject<SpeakingSimulatorConfig> _currentSpeakingSimulatorConfigSubject;
    private static readonly BehaviorSubject<MusicPlayerConfig> _currentMusicPlayerConfigSubject;
    private static readonly BehaviorSubject<EvolutionCalculatorConfig> _currentEvolutionCalculatorConfigSubject;
    private static readonly BehaviorSubject<TamerVisionConfig> _currentTamerVisionConfigSubject;
    private static readonly BehaviorSubject<DigiRadarConfig> _currentDigiRadarConfigSubject;
    private static readonly BehaviorSubject<DigiMapConfig> _currentDigiMapConfigSubject;

    // Must stay outside the install directory: Velopack replaces that directory on every update. Tests point it at a temporary file.
    internal static string ConfigFilePath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DW1Tool", "userconfig.json");

    static UserConfigurationManager()
    {
        _userConfiguration = GetConfiguration();

        GeneralConfig = _userConfiguration.GeneralConfig;
        MusicPlayerConfig = _userConfiguration.MusicPlayerConfig;
        SpeakingSimulatorConfig = _userConfiguration.SpeakingSimulatorConfig;
        EvolutionCalculatorConfig = _userConfiguration.EvolutionCalculatorConfig;
        EmulatorLinkConfig = _userConfiguration.EmulatorLinkConfiguration;
        TamerVisionConfig = _userConfiguration.TamerVisionConfig;
        DigiRadarConfig = _userConfiguration.DigiRadarConfig;
        DigiMapConfig = _userConfiguration.DigiMapConfig;

        _currentSpeakingSimulatorConfigSubject = new BehaviorSubject<SpeakingSimulatorConfig>(SpeakingSimulatorConfig);
        CurrentSpeakingSimulatorConfig = _currentSpeakingSimulatorConfigSubject.AsObservable();

        _currentMusicPlayerConfigSubject = new BehaviorSubject<MusicPlayerConfig>(MusicPlayerConfig);
        CurrentMusicPlayerConfig = _currentMusicPlayerConfigSubject.AsObservable();

        _currentEvolutionCalculatorConfigSubject = new BehaviorSubject<EvolutionCalculatorConfig>(EvolutionCalculatorConfig);
        CurrentEvolutionCalculatorConfig = _currentEvolutionCalculatorConfigSubject.AsObservable();

        _currentTamerVisionConfigSubject = new BehaviorSubject<TamerVisionConfig>(TamerVisionConfig);
        CurrentTamerVisionConfig = _currentTamerVisionConfigSubject.AsObservable();

        _currentDigiRadarConfigSubject = new BehaviorSubject<DigiRadarConfig>(DigiRadarConfig);
        CurrentDigiRadarConfig = _currentDigiRadarConfigSubject.AsObservable();

        _currentDigiMapConfigSubject = new BehaviorSubject<DigiMapConfig>(DigiMapConfig);
        CurrentDigiMapConfig = _currentDigiMapConfigSubject.AsObservable();
    }

    public static IObservable<SpeakingSimulatorConfig> CurrentSpeakingSimulatorConfig { get; }
    public static IObservable<MusicPlayerConfig> CurrentMusicPlayerConfig { get; }
    public static IObservable<EvolutionCalculatorConfig> CurrentEvolutionCalculatorConfig { get; }
    public static IObservable<TamerVisionConfig> CurrentTamerVisionConfig { get; }
    public static IObservable<DigiRadarConfig> CurrentDigiRadarConfig { get; }
    public static IObservable<DigiMapConfig> CurrentDigiMapConfig { get; }

    public static GeneralConfig GeneralConfig { get; }

    public static MusicPlayerConfig MusicPlayerConfig { get; }

    public static SpeakingSimulatorConfig SpeakingSimulatorConfig { get; }

    public static EvolutionCalculatorConfig EvolutionCalculatorConfig { get; }

    public static EmulatorLinkConfig EmulatorLinkConfig { get; }

    public static TamerVisionConfig TamerVisionConfig { get; }

    public static DigiRadarConfig DigiRadarConfig { get; }

    public static DigiMapConfig DigiMapConfig { get; }

    public static void SetNarratorMode(NarratorMode mode)
    {
        SpeakingSimulatorConfig.NarratorMode = mode;

        _currentSpeakingSimulatorConfigSubject.OnNext(SpeakingSimulatorConfig);
    }

    public static void SetVolume(int volume)
    {
        MusicPlayerConfig.Volume = volume;

        _currentMusicPlayerConfigSubject.OnNext(MusicPlayerConfig);
    }

    public static void SetMuteIsOn(MuteMode muteMode)
    {
        MusicPlayerConfig.MuteMode = muteMode;

        _currentMusicPlayerConfigSubject.OnNext(MusicPlayerConfig);
    }

    public static void SetShuffleModeIsOn(ShuffleMode shuffleMode)
    {
        MusicPlayerConfig.ShuffleMode = shuffleMode;

        _currentMusicPlayerConfigSubject.OnNext(MusicPlayerConfig);
    }

    public static void SetRepeatModeIsSingle(RepeatMode repeatMode)
    {
        MusicPlayerConfig.RepeatMode = repeatMode;

        _currentMusicPlayerConfigSubject.OnNext(MusicPlayerConfig);
    }

    public static void SetOnCloseAction(MusicPlayerOnCloseAction onCloseAction)
    {
        MusicPlayerConfig.OnCloseAction = onCloseAction;

        _currentMusicPlayerConfigSubject.OnNext(MusicPlayerConfig);
    }

    public static void SetEvolutionCalculatorMode(GameVariant mode)
    {
        EvolutionCalculatorConfig.GameVariant = mode;

        _currentEvolutionCalculatorConfigSubject.OnNext(EvolutionCalculatorConfig);
    }

    public static void SetAutoDetectGameVariant(bool autoDetect)
    {
        EvolutionCalculatorConfig.AutoDetectGameVariant = autoDetect;

        _currentEvolutionCalculatorConfigSubject.OnNext(EvolutionCalculatorConfig);
    }

    public static void SetEmulatorProcessName(string processName)
    {
        if (EmulatorLinkConfig.SelectedProcessName == processName)
        {
            return;
        }

        EmulatorLinkConfig.SelectedProcessName = processName;

        EmulatorLinkEventHub.SignalEmulatorProcessNameChanged(EmulatorLinkConfig.SelectedProcessName);
    }

    public static void SetEmulatorLinkSyncMode(EmulatorLinkSyncMode mode)
    {
        EmulatorLinkConfig.EmulatorLinkSyncMode = mode;

        EmulatorLinkEventHub.SignalEmulatorLinkSyncModeChanged(EmulatorLinkConfig.EmulatorLinkSyncMode);
    }

    public static void SetTamerVisionShowEvo(bool showEvo)
    {
        TamerVisionConfig.ShowEvo = showEvo;

        _currentTamerVisionConfigSubject.OnNext(TamerVisionConfig);
    }

    public static void SetTamerVisionEvoResultMask(EvoResultMask evoResultMask)
    {
        TamerVisionConfig.EvoResultMask = evoResultMask;

        _currentTamerVisionConfigSubject.OnNext(TamerVisionConfig);
    }

    public static void ChangeDigiRadarConfig(Action<DigiRadarConfig> change)
    {
        change(DigiRadarConfig);

        _currentDigiRadarConfigSubject.OnNext(DigiRadarConfig);
    }

    public static void ChangeDigiMapConfig(Action<DigiMapConfig> change)
    {
        change(DigiMapConfig);

        _currentDigiMapConfigSubject.OnNext(DigiMapConfig);
    }

    public static void SaveConfiguration()
    {
        try
        {
            string json = JsonSerializer.Serialize(_userConfiguration, _jsonSerializerOptions);
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigFilePath)!);
            File.WriteAllText(ConfigFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Failed to save configuration: {ex.Message}");
        }
    }

    internal static UserConfiguration GetConfiguration()
    {
        if (!File.Exists(ConfigFilePath))
        {
            return new UserConfiguration();
        }

        try
        {
            string json = File.ReadAllText(ConfigFilePath);
            return JsonSerializer.Deserialize<UserConfiguration>(json) ?? new UserConfiguration();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error loading configuration: {ex.Message}");

            return new UserConfiguration();
        }
    }
}