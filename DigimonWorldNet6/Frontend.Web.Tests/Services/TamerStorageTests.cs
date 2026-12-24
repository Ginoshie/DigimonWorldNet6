using DigimonWorld.Frontend.Web.Services;
using Domain;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.Web.Tests.Services;

[TestFixture]
public sealed class TamerStorageTests
{
    [SetUp]
    public void SetUp()
    {
        // Arrange: undo what earlier tests left in the static state.
        Session.HistoricEvolutions.Clear();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
    }

    [Test]
    public void Parse_ShouldReturnTheSavedData_WhenItWasSerialized()
    {
        // Arrange
        TamerData data = new()
        {
            GameVariant = GameVariant.Vice | GameVariant.MyotismonPatch,
            Digimon = DigimonName.Devimon,
            Hp = 1234,
            Happiness = -100,
            HistoricEvolutions = [DigimonName.Botamon, DigimonName.Myotismon]
        };

        // Act
        TamerData result = TamerStorage.Parse(TamerStorage.Serialize(data));

        // Assert
        result.GameVariant.ShouldBe(data.GameVariant);
        result.Digimon.ShouldBe(DigimonName.Devimon);
        result.Hp.ShouldBe(1234);
        result.Happiness.ShouldBe(-100);
        result.HistoricEvolutions.ShouldBe([DigimonName.Botamon, DigimonName.Myotismon]);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("not json")]
    [TestCase("null")]
    [TestCase("""{"Digimon":"Missingno"}""")]
    public void Parse_ShouldReturnDefaults_WhenTheTextIsUnusable(string? json)
    {
        // Act
        TamerData result = TamerStorage.Parse(json);

        // Assert
        result.Digimon.ShouldBe(DigimonName.Agumon);
        result.HistoricEvolutions.ShouldBeEmpty();
    }

    [Test]
    public void ApplyToEngine_ShouldPassOnVariantAndHistoricEvolutions()
    {
        // Arrange
        TamerStorage.Current.GameVariant = GameVariant.Vice;
        TamerStorage.Current.HistoricEvolutions = [DigimonName.Greymon];

        // Act
        TamerStorage.ApplyToEngine();

        // Assert
        UserConfigurationManager.EvolutionCalculatorConfig.GameVariant.ShouldBe(GameVariant.Vice);
        Session.HistoricEvolutions.ShouldBe([DigimonName.Greymon]);
    }

    [Test]
    public void ApplyToEngine_ShouldPickAnotherDigimon_WhenTheVersionDoesNotHaveIt()
    {
        // Arrange
        TamerStorage.Current.GameVariant = GameVariant.Original;
        TamerStorage.Current.Digimon = DigimonName.Machinedramon;

        // Act
        TamerStorage.ApplyToEngine();

        // Assert
        TamerStorage.Current.Digimon.ShouldBe(DigimonName.Agumon);
    }

    [Test]
    public void Parse_ShouldRepairData_WhenSavedDataIsOutOfRange()
    {
        // Act
        TamerData data = TamerStorage.Parse("{\"GameVariant\":0,\"Off\":123456,\"Happiness\":-500,\"HistoricEvolutions\":[\"Agumon\",\"Agumon\",9999]}");

        // Assert
        data.GameVariant.ShouldBe(GameVariant.Original);
        data.Off.ShouldBe(999);
        data.Happiness.ShouldBe(-100);
        data.HistoricEvolutions.ShouldBe([DigimonName.Agumon]);
    }

    [Test]
    public void Parse_ShouldGiveEmptyList_WhenHistoricEvolutionsIsNull()
    {
        // Act
        TamerData data = TamerStorage.Parse("{\"HistoricEvolutions\":null}");

        // Assert
        data.HistoricEvolutions.ShouldBeEmpty();
    }
}