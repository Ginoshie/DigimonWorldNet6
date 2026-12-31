using DigimonWorld.Frontend.Common.HistoricEvolutionPicker;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.HistoricEvolutionPicker;
using Domain;
using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.HistoricEvolutionPicker;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class HistoricEvolutionPickerViewModelTests
{
    private readonly List<IDisposable> _disposables = [];

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        Session.HistoricEvolutions.Clear();
    }

    [TearDown]
    public void TearDown()
    {
        _disposables.ForEach(disposable => disposable.Dispose());
        _disposables.Clear();
        Session.HistoricEvolutions.Clear();
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Original);
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void Icons_ShouldShowExactlyTheDigimonInTheGame_ForEveryVariant(GameVariant variant)
    {
        // Arrange
        using HistoricEvolutionPickerViewModel sut = new();

        // Act
        UserConfigurationManager.SetEvolutionCalculatorMode(variant);
        UiThread.ProcessQueue();

        // Assert
        sut.FreshStageIcons.Concat(sut.InTrainingStageIcons).Concat(sut.RookieStageIcons).Concat(sut.ChampionStageIcons).Concat(sut.UltimateStageIcons)
            .Select(icon => icon.DigimonName)
            .ShouldBe(DigimonTypes.Get(variant).Where(digimon => digimon != DigimonName.None), ignoreOrder: true);
    }

    [Test]
    public void Icons_ShouldShowTheVersionImmediately_WhenOpened()
    {
        // Arrange
        UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice | GameVariant.MyotismonPatch);

        // Act
        using HistoricEvolutionPickerViewModel sut = new();

        // Assert
        sut.UltimateStageIcons.ShouldContain(icon => icon.DigimonName == DigimonName.Myotismon);
    }

    [Test]
    public void Icons_ShouldChangeOnUiThread_WhenVersionIsDetectedInTheBackground()
    {
        // Arrange
        HistoricEvolutionPickerViewModel sut = new();
        _disposables.Add(sut);
        List<int> threads = [];
        sut.PropertyChanged += (_, _) => threads.Add(Environment.CurrentManagedThreadId);

        // Act
        Task.Run(() => UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice)).Wait();
        UiThread.WaitUntil(() => sut.UltimateStageIcons.Any(icon => icon.DigimonName == DigimonName.Gigadramon), "the icons are updated");

        // Assert
        threads.ShouldNotBeEmpty();
        threads.ShouldAllBe(thread => thread == Environment.CurrentManagedThreadId);
    }

    [Test]
    public void IconClick_ShouldToggleHistoricEvolution_WhenClickedTwice()
    {
        // Arrange
        using HistoricEvolutionPickerViewModel sut = new();

        // Act & Assert
        sut.HistoricEvolutionClickedCommand.Execute(sut.RookieStageIcons[0]);
        Session.HistoricEvolutions.ShouldBe([sut.RookieStageIcons[0].DigimonName]);

        sut.HistoricEvolutionClickedCommand.Execute(sut.RookieStageIcons[0]);
        Session.HistoricEvolutions.ShouldBeEmpty();
    }

    [Test]
    public void Page_ShouldTellTheViewWhatChanged_WhenADigimonIsClickedOrTheVersionChanges()
    {
        // Arrange
        using HistoricEvolutionPickerViewModel sut = new();
        List<string?> told = [];
        sut.PropertyChanged += (_, args) => told.Add(args.PropertyName);

        // Act & Assert
        sut.HistoricEvolutionClickedCommand.Execute(sut.RookieStageIcons[0]);
        told.ShouldBe([nameof(sut.HistoricEvolutions)]);
        sut.HistoricEvolutions.ShouldBe([sut.RookieStageIcons[0].DigimonName]);

        sut.ShouldTellEveryChange(() =>
        {
            UserConfigurationManager.SetEvolutionCalculatorMode(GameVariant.Vice);
            UiThread.ProcessQueue();
        });
    }
}