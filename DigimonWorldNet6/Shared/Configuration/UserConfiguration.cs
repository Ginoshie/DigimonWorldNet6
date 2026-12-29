namespace Shared.Configuration;

public class UserConfiguration
{
    public GeneralConfig GeneralConfig { get; init; } = new();

    public SpeakingSimulatorConfig SpeakingSimulatorConfig { get; init; } = new();

    public MusicPlayerConfig MusicPlayerConfig { get; init; } = new();

    public EvolutionCalculatorConfig EvolutionCalculatorConfig { get; init; } = new();

    public EmulatorLinkConfig EmulatorLinkConfiguration { get; init; } = new();

    public TamerVisionConfig TamerVisionConfig { get; init; } = new();

    public DigiRadarConfig DigiRadarConfig { get; init; } = new();

    public DigiMapConfig DigiMapConfig { get; init; } = new();
}