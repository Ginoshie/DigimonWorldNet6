using Shared.Enums;

namespace Shared.Configuration;

public sealed class GeneralConfig
{
    public SlideSpeed SlideSpeed { get; set; } = SlideSpeed.Medium;
    public StartPage StartPage { get; set; } = StartPage.EvolutionCalculator;
}