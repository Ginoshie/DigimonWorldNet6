using System.Collections.Concurrent;
using Avalonia.Logging;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;

namespace Frontend.Handheld.Tests;

/// <summary>Keeps the settings of the developer out of the tests, and collects the warnings about bindings.</summary>
[SetUpFixture]
public sealed class TestSetup
{
    public static ConcurrentQueue<string> BindingProblems { get; } = [];

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        UserConfigurationManager.ConfigFilePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "test-userconfig.json");
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        UserConfigurationManager.GeneralConfig.StartPage = StartPage.EvolutionCalculator;
        Logger.Sink = new BindingSink();
    }

    private sealed class BindingSink : ILogSink
    {
        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == LogArea.Binding;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            string values = string.Join(", ", propertyValues);

            // Nothing is chosen yet, like the number of a closed number pad.
            if (!values.Contains("Value is null"))
            {
                BindingProblems.Enqueue($"{source?.GetType().Name}: {messageTemplate} {values}");
            }
        }
    }
}