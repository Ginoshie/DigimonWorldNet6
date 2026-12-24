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
        sut.Find($"input[aria-label='{field.Label}']").Change("7");

        // Assert
        StatField.All.Where(other => other.Get(Data) == 7).ShouldBe([field]);
        field.Get(GetSavedData()).ShouldBe(7);
    }

    [TestCaseSource(nameof(Fields))]
    public void NumberField_ShouldMoveToTheNearestLimit_WhenTheNumberIsOutOfRange(StatField field)
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();
        string selector = $"input[aria-label='{field.Label}']";

        // Act & Assert
        sut.Find(selector).Change("99999");
        field.Get(Data).ShouldBe(field.Maximum);
        sut.Find(selector).GetAttribute("value").ShouldBe(field.Maximum.ToString());

        sut.Find(selector).Change("-99999");
        field.Get(Data).ShouldBe(field.Minimum);
        sut.Find(selector).GetAttribute("value").ShouldBe(field.Minimum.ToString());
    }

    [Test]
    public void NumberField_ShouldShowTheFocus_OnlyAfterTheTabKey()
    {
        // Arrange
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act
        sut.Find("input[aria-label=HP]").KeyUp("5");
        bool afterTyping = sut.Find("input[aria-label=HP]").ClassList.Contains("tabbed");
        sut.Find("input[aria-label=HP]").KeyUp("Tab");
        bool afterTab = sut.Find("input[aria-label=HP]").ClassList.Contains("tabbed");
        sut.Find("input[aria-label=HP]").Blur();
        bool afterLeaving = sut.Find("input[aria-label=HP]").ClassList.Contains("tabbed");

        // Assert
        afterTyping.ShouldBeFalse();
        afterTab.ShouldBeTrue();
        afterLeaving.ShouldBeFalse();
    }

    [TestCase("")]
    [TestCase("abc")]
    [TestCase("1.5")]
    [TestCase(null)]
    public void NumberField_ShouldBecomeZero_WhenTheTextIsNotAWholeNumber(string? text)
    {
        // Arrange
        Data.Hp = 100;
        IRenderedComponent<TamerForm> sut = RenderForm();

        // Act
        sut.Find("input[aria-label=HP]").Change(text);

        // Assert
        Data.Hp.ShouldBe(0);
        sut.Find("input[aria-label=HP]").GetAttribute("value").ShouldBe("0");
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

    private IRenderedComponent<TamerForm> RenderForm(GameVariant variant = GameVariant.Original) =>
        Context.Render<TamerForm>(parameters => parameters.Add(form => form.GameVariant, variant));
}