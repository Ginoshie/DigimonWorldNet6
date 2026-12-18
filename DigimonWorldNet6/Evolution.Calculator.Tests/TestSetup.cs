using NUnit.Framework;
using Shared.Enums;
using Shared.Services;

namespace Evolution.Calculator.Tests;

/// <summary>
/// Saved settings live in the user profile, so pin the game variant instead of inheriting the developer's own.
/// </summary>
[SetUpFixture]
public sealed class TestSetup
{
    [OneTimeSetUp]
    public void OneTimeSetUp() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
}