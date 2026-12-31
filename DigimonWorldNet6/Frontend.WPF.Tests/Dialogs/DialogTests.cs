using System.Windows;
using DigimonWorld.Frontend.WPF.Windows.Dialogs;
using NUnit.Framework;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.Dialogs;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class DialogTests
{
    private NarratorMode _originalMode;

    [SetUp]
    public void SetUp()
    {
        _originalMode = UserConfigurationManager.SpeakingSimulatorConfig.NarratorMode;
        UserConfigurationManager.SetNarratorMode(NarratorMode.Instant);
        UiThread.Initialize();
    }

    [TearDown]
    public void TearDown()
    {
        UserConfigurationManager.SetNarratorMode(_originalMode);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void YesNoDialog_ShouldOnlyGiveYes_WhenTheUserPressesIt()
    {
        // Arrange
        JijimonYesNoDialog sut = new("Shall we fetch this update?");
        JijimonYesNoDialogViewModel viewModel = (JijimonYesNoDialogViewModel)sut.DataContext;
        bool isClosed = false;
        sut.Closed += (_, _) => isClosed = true;

        // Act & Assert
        UiThread.WaitUntil(() => viewModel.Message == "Shall we fetch this update?", "Jijimon has asked it");
        (viewModel.FullMessage, viewModel.ButtonsVisible, sut.Result, isClosed).ShouldBe(("Shall we fetch this update?", true, false, false));

        viewModel.YesCommand.Execute(null);
        (sut.Result, isClosed).ShouldBe((true, true));
    }

    [Test]
    public void YesNoDialog_ShouldHaveNoButtons_WhenItOnlyShowsThatTheAppIsBusy()
    {
        // Arrange
        JijimonYesNoDialog sut = new("Let me fetch that for you...");
        JijimonYesNoDialogViewModel viewModel = (JijimonYesNoDialogViewModel)sut.DataContext;

        // Act
        viewModel.ShouldTellEveryChange(viewModel.HideButtons);

        // Assert
        viewModel.ButtonsVisible.ShouldBeFalse();
        sut.Close();
    }

    [TestCase(null, false)]
    [TestCase("", false)]
    [TestCase("https://example.com", true)]
    public void ErrorDialog_ShouldOnlyHaveAButtonForTheLink_WhenThereIsOne(string? link, bool expected)
    {
        // Act
        NanimonErrorDialog sut = new("Nanimon", "The update broke!", link);
        NanimonErrorDialogViewModel viewModel = (NanimonErrorDialogViewModel)sut.DataContext;

        // Assert
        UiThread.WaitUntil(() => viewModel.Message == "The update broke!", "Nanimon has said it");
        (viewModel.NarratorName, viewModel.FullMessage, viewModel.LinkUrl, viewModel.HasLink).ShouldBe(("Nanimon", "The update broke!", link, expected));
        sut.Close();
    }
}