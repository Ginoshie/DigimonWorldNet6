using AngleSharp.Dom;
using Bunit;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.Web.Components;
using DigimonWorld.Frontend.Web.Services;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Components;

[TestFixture]
public sealed class TamerFormTests : WebTestBase
{
    private static IEnumerable<TestCaseData> Fields() => StatField.All.Select(field => new TestCaseData(field).SetArgDisplayNames(field.Label));

    [TestCaseSource(nameof(Fields))]
    public void NumberField_ShouldStoreTheNumberInItsOwnStat_ForEveryField(StatField field)
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act
        Fill(sut, field, "7");

        // Assert
        StatField.All.Where(other => other.Get(Data) == 7).ShouldBe([field]);
        field.Get(GetSavedData()).ShouldBe(7);
    }

    [TestCaseSource(nameof(Fields))]
    public void NumberField_ShouldOnlyStoreANumberWithinTheLimits_ForEveryField(StatField field)
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act & Assert
        Fill(sut, field, field.Minimum.ToString());
        field.Get(Data).ShouldBe(field.Minimum);

        Fill(sut, field, field.Maximum.ToString());
        field.Get(Data).ShouldBe(field.Maximum);

        Fill(sut, field, (field.Maximum + 1).ToString());
        field.Get(Data).ShouldBe(field.Maximum);

        Fill(sut, field, (field.Minimum - 1).ToString());
        field.Get(Data).ShouldBe(field.Maximum);
        Input(sut, field).GetAttribute("value").ShouldBe(field.Maximum.ToString());
    }

    [TestCase("")]
    [TestCase("abc")]
    [TestCase("1.5")]
    [TestCase(null)]
    public void NumberField_ShouldPutTheNumberBackAndStoreNothing_WhenTheTextIsNotAWholeNumber(string? text)
    {
        // Arrange
        Data.Hp = 100;
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act
        Fill(sut, StatField.Hp, text);

        // Assert
        Data.Hp.ShouldBe(100);
        Input(sut, StatField.Hp).GetAttribute("value").ShouldBe("100");
        Context.JSInterop.Invocations["localStorage.setItem"].ShouldBeEmpty();
    }

    [Test]
    public void NumberField_ShouldBeEmptyAndStoreNothing_WhileItHasTheFocus()
    {
        // Arrange
        Data.Hp = 100;
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act & Assert
        Input(sut, StatField.Hp).Focus();
        Input(sut, StatField.Hp).GetAttribute("value").ShouldBeNullOrEmpty();

        Input(sut, StatField.Hp).Input("7");
        Data.Hp.ShouldBe(100);

        Input(sut, StatField.Hp).Blur();
        Data.Hp.ShouldBe(7);
        Input(sut, StatField.Hp).GetAttribute("value").ShouldBe("7");
    }

    [Test]
    public void NumberField_ShouldKeepTheNumber_WhenItIsEnteredAgainAndLeftEmpty()
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();
        Fill(sut, StatField.Hp, "7");

        // Act
        Input(sut, StatField.Hp).Focus();
        Input(sut, StatField.Hp).Blur();

        // Assert
        Data.Hp.ShouldBe(7);
        Input(sut, StatField.Hp).GetAttribute("value").ShouldBe("7");
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    public void DigimonSelect_ShouldListEveryDigimonOfTheVersionByStage(GameVariant variant)
    {
        // Act
        IRenderedComponent<TamerForm> sut = RenderForm(variant);

        // Assert
        foreach (EvolutionStage stage in Enum.GetValues<EvolutionStage>())
        {
            sut.FindAll($"optgroup[label={stage}] option").Select(option => option.TextContent)
                .ShouldBe(DigimonDisplayOrder.Get(variant, stage).Select(digimon => digimon.ToString()));
        }
    }

    [Test]
    public void DigimonSelect_ShouldStoreTheDigimon_WhenAnotherIsPicked()
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act
        sut.Find("select").Change(nameof(DigimonName.Greymon));

        // Assert
        Data.Digimon.ShouldBe(DigimonName.Greymon);
        GetSavedData().Digimon.ShouldBe(DigimonName.Greymon);
    }

    private static IElement Input(IRenderedComponent<TamerForm> sut, StatField field) => sut.Find($"input[aria-label='{field.Label}']");

    private static void Fill(IRenderedComponent<TamerForm> sut, StatField field, string? text)
    {
        Input(sut, field).Focus();
        Input(sut, field).Input(text);
        Input(sut, field).Blur();
    }

    private IRenderedComponent<TamerForm> RenderForm(GameVariant variant = GameVariant.Original) =>
        Context.Render<TamerForm>(parameters => parameters.Add(form => form.GameVariant, variant));
}