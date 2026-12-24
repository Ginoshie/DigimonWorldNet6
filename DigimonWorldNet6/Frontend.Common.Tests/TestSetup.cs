using NUnit.Framework;
using Shared.Enums;
using Shared.Services;

namespace Frontend.Common.Tests;

/// <summary>
/// Saved settings live in the user profile, so pin the ones tests depend on instead of inheriting the developer's own.
/// </summary>
[SetUpFixture]
public sealed class TestSetup
{
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);

        // Never overwrite the developer's own settings.
        UserConfigurationManager.ConfigFilePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "test-userconfig.json");
    }
}
