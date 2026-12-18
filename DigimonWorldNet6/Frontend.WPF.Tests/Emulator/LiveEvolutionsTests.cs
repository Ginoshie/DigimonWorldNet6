using DigimonWorld.Evolution.Calculator.Core;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.EvoTreeHelper;
using Domain;
using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class LiveEvolutionsTests
{
    private const int AGUMON_ID = 3;
    private const byte DEVIMON_ID = 6;

    [Test]
    public void Evolutions_ShouldComeFromGameWhileConnected_AndFromStoredDataOtherwise()
    {
        // Arrange - a game in which Agumon only evolves into Devimon, which the stored data does not know
        Session.HistoricEvolutions.Clear();
        EvolutionCalculationInput input = new(DigimonName.Agumon, 100, 100, 100, 100, 100, 100, 1, 30, 0, 0, 0, 0);
        EvolutionResult[] stored = GetAgumonEvolutions();

        using (FakeEmulatorProcess emulator = new())
        {
            EvolutionTables tables = new(emulator.WriteByte);
            tables.WriteName(DEVIMON_ID, "Devimon");
            tables.WriteEvolutions(AGUMON_ID, DEVIMON_ID);
            tables.WriteRequirement(DEVIMON_ID, -1, -1, -1, 100, -1, -1, -1, 1, 30, -1, -1, -1, 35, 16);
            LiveMemoryReader.Instance.Start();
            emulator.InsertGame();
            UiThread.WaitUntil(() => LiveMemoryReader.Instance.Connected, "the emulator is connected");

            // Act & Assert
            GetAgumonEvolutions().ShouldBe([EvolutionResult.Devimon]);
            ServiceRelay.CalculateEvolutionResult(input).ShouldBe(EvolutionResult.Devimon);
        }

        UiThread.WaitUntil(() => !LiveMemoryReader.Instance.Connected, "the emulator is disconnected");
        stored.Length.ShouldBe(6);
        GetAgumonEvolutions().ShouldBe(stored);
        ServiceRelay.CalculateEvolutionResult(input).ShouldNotBe(EvolutionResult.Devimon);
    }

    private static EvolutionResult[] GetAgumonEvolutions() =>
        EvolutionPathProvider.GetEvolutionCriteria(DigimonName.Agumon).Select(criteria => criteria.EvolutionResult).ToArray();
}