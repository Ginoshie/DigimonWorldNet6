using DigimonWorld.Frontend.Common.DigiRadar;
using System.Windows;
using System.Windows.Media.Imaging;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Configuration;
using Shared.Services;
using Shared.Services.Events;

using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class DigiRadarViewModelTests
{
    private FakeDisc _disc = null!;
    private DigiRadarViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _disc = new FakeDisc();
        _sut = new DigiRadarViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        ChangeConfig(config =>
        {
            config.ShowItems = config.ShowRecruits = config.ShowEnemies = config.ShowRoutes = true;
            config.ShowItemLabels = config.ShowRecruitLabels = config.ShowResidentLabels = config.ShowEnemyLabels = config.ShowPercentages = config.ShowLearnableMoves = config.ShowUnlearnableMoves = true;
        });
        _sut.Dispose();
        _disc.Dispose();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void Andromon_ShouldAskForTheGame_WhenThereIsNoDisc()
    {
        // Assert
        _sut.HasDisc.ShouldBeFalse();
        _sut.Andromon.IsShown.ShouldBeTrue();
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.NOT_CONNECTED_TEXT);
        _sut.Map.ShouldBeNull();
    }

    [Test]
    public void OpenDisc_ShouldTellWhy_WhenTheFileIsOfAnotherVersion()
    {
        // Arrange
        using FakeDisc europe = new(programName: "SLES_029.14");

        // Act & Assert
        _sut.OpenDisc(europe.Path).ShouldBeFalse();
        _sut.HasDisc.ShouldBeFalse();
        _sut.Andromon.FullText.ShouldBe("This is the PAL version.\n\n" + AndromonMapNarratorText.WRONG_FILE_TEXT);
        _sut.Map.ShouldBeNull();
        _sut.Enemies.ShouldBeEmpty();
        _sut.OpenDisc(_disc.Path + ".missing").ShouldBeFalse();
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.CANNOT_OPEN_TEXT);
    }

    [Test]
    public void OpenDisc_ShouldKeepTheLoadedFile_WhenAnotherOneCannotBeUsed()
    {
        // Arrange
        using FakeDisc europe = new(programName: "SLES_029.14");
        _sut.OpenDisc(_disc.Path);

        // Act
        bool isLoaded = _sut.OpenDisc(europe.Path);

        // Assert
        isLoaded.ShouldBeFalse();
        _sut.DiscPath.ShouldBe(_disc.Path);
        _sut.DiscProblem.ShouldBe("This is the PAL version, choose a US version ROM.");
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.ROUTES_TEXT);
        _sut.Enemies.Count.ShouldBe(2);
    }

    [Test]
    public void SelectedArea_ShouldTellWhatToDo_WhenTheFileIsReplacedByADamagedOne()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        File.WriteAllBytes(_disc.Path, new byte[new FileInfo(_disc.Path).Length]);

        // Act
        _sut.SelectedArea = "Canyon";

        // Assert
        _sut.Map.ShouldBeNull();
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.CANNOT_OPEN_TEXT);

        // Act & Assert: choosing the same file again does not keep the old one.
        _sut.UseDisc(_disc.Path).ShouldBeFalse();
        _sut.HasDisc.ShouldBeFalse();
    }

    [Test]
    public void Lists_ShouldStayTheSame_WhenNothingOnTheScreenChanges()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        object?[] before = GetContent();

        // Act
        EmulatorLinkEventHub.SignalGameProgressSynchronized();
        UiThread.ProcessQueue();

        // Assert
        GetContent().Zip(before).ShouldAllBe(pair => ReferenceEquals(pair.First, pair.Second));

        object?[] GetContent() => [_sut.Map, _sut.Periods, _sut.SelectedPeriod, _sut.Items, _sut.Recruits, _sut.Enemies, _sut.ItemMarkers, _sut.DigimonMarkers];
    }

    [Test]
    public void IsShown_ShouldPutOffTheUpdate_UntilTheUserComesBack()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        _sut.IsShown = false;

        // Act
        ChangeConfig(config => config.ShowEnemies = false);

        // Assert
        _sut.Enemies.Count.ShouldBe(2);
        _sut.IsShown = true;
        _sut.Enemies.ShouldBeEmpty();
    }

    [Test]
    public void OpenDisc_ShouldShowTheFirstScreen_WhenThereIsNoConnection()
    {
        // Act
        _sut.OpenDisc(_disc.Path).ShouldBeTrue();

        // Assert
        _sut.Areas.ShouldBe(["Forest", "Canyon"]);
        _sut.SelectedArea.ShouldBe("Forest");
        _sut.Screens.Select(screen => screen.Name).ShouldBe(["Screen 1", "Screen 2"]);
        _sut.SelectedScreen.ShouldBe(_sut.Screens[0]);
        _sut.Message.ShouldBeEmpty();
        _sut.CanShowCurrentScreen.ShouldBeFalse();
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.ROUTES_TEXT);
        _sut.Recruits.Select(recruit => (recruit.Name, recruit.Details)).ShouldBe([("* Agumon *", "Can be recruited")]);
        _sut.Items.Select(item => (item.Name, item.Chance)).ShouldBe([("Steak", "100%")]);
        _sut.Enemies.Select(enemy => enemy.Name).ShouldBe(["Weedmon", "Goburimon"], ignoreOrder: true);
        _sut.Enemies.SelectMany(enemy => enemy.Moves).ShouldAllBe(move => move.Status == MoveStatus.Unknown);
    }

    [TestCase("WereGarurumon", "Panjyamon", "US version, no mod")]
    [TestCase("Machinedramon", "WereGarurumon", "US version, Vice")]
    [TestCase("Myotismon", "WereGarurumon", "US version, Vice with Myotismon patch")]
    [TestCase("Machinedramon", "Panjyamon", "US version, Vice with Panjyamon patch")]
    [TestCase("Myotismon", "Panjyamon", "US version, Vice with Myotismon and Panjyamon patches")]
    [TestCase("Somemon", "Panjyamon", "US version, unknown mod")]
    public void DiscVersion_ShouldTellTheMod_WhenTheGameIsLoaded(string digimon62, string digimon63, string expected)
    {
        // Arrange
        using FakeDisc disc = new(digimon62: digimon62, digimon63: digimon63);
        _sut.DiscVersion.ShouldBeEmpty();

        // Act
        _sut.OpenDisc(disc.Path);

        // Assert
        _sut.DiscVersion.ShouldBe(expected);
        _sut.DiscPath.ShouldBe(disc.Path);
    }

    [Test]
    public void Unload_ShouldForgetTheFile_WhenOneIsLoaded()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        UserConfigurationManager.DigiRadarConfig.DiscPath = _disc.Path;

        // Act
        _sut.UnloadDisc();

        // Assert
        UserConfigurationManager.GetConfiguration().DigiRadarConfig.DiscPath.ShouldBeNull();
        _sut.HasDisc.ShouldBeFalse();
        _sut.Andromon.IsShown.ShouldBeTrue();
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.NOT_CONNECTED_TEXT);
        (_sut.DiscVersion, _sut.DiscPath).ShouldBe((string.Empty, string.Empty));
        _sut.Map.ShouldBeNull();
        _sut.Enemies.ShouldBeEmpty();
    }

    [Test]
    public void Places_ShouldBeNextToEachOther_WhenADoorConnectsThem()
    {
        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert
        _sut.Places.Select(place => (place.Column, place.Row)).ShouldBe([(0, 0), (1, 0)]);
        PlaceConnection connection = _sut.PlaceConnections.ShouldHaveSingleItem();
        (connection.From, connection.To).ShouldBe((0, 1));
        connection.FromExit!.X.ShouldBeGreaterThan(0);
        connection.ToExit!.X.ShouldBeLessThan(0);
    }

    [Test]
    public void SelectedArea_ShouldShowItsFirstScreen_WhenItChanges()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);

        // Act
        _sut.SelectedArea = "Canyon";

        // Assert
        _sut.SelectedScreen!.Id.ShouldBe((byte)3);
        _sut.Message.ShouldBe("No items or Digimon on this screen.");
        _sut.Map.ShouldNotBeNull();
        _sut.DigimonMarkers.ShouldBeEmpty();
        _sut.Movements.ShouldBeEmpty();
    }

    [Test]
    public void Screens_ShouldHaveAPicture_WhenTheGameIsLoaded()
    {
        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert
        BitmapSource picture = _sut.Screens[1].Picture.ShouldBeAssignableTo<BitmapSource>()!;
        (picture.PixelWidth, picture.PixelHeight).ShouldBe((256, 128));
        picture.IsFrozen.ShouldBeTrue();
    }

    [Test]
    public void Places_ShouldHaveEveryScreenOnce_WhenThereAreVersions()
    {
        // Arrange
        using FakeDisc disc = new(hasVersions: true);

        // Act
        _sut.OpenDisc(disc.Path);

        // Assert
        PlaceOption place = _sut.Places.ShouldHaveSingleItem();
        (place.Name, place.VersionCount).ShouldBe(("Screen 1", "2 variants"));
        _sut.Screens.Select(screen => screen.Name).ShouldBe(["Screen 1A", "Screen 1B"]);
        _sut.Versions.ShouldBe(_sut.Screens);
        _sut.VersionsHeader.ShouldNotBeEmpty();

        _sut.SelectedVersion = _sut.Versions[1];
        _sut.SelectedScreen!.Id.ShouldBe((byte)2);
        _sut.SelectedPlace.ShouldBe(place);

        _sut.SelectedArea = "Canyon";
        _sut.Versions.ShouldBeEmpty();
        _sut.VersionsHeader.ShouldBeEmpty();
        _sut.SelectedPlace!.VersionCount.ShouldBeEmpty();
    }

    [Test]
    public void Screens_ShouldHaveNoPicture_WhenTheGameFileIsGone()
    {
        // Arrange
        FakeDisc disc = new();
        _sut.OpenDisc(disc.Path);
        disc.Dispose();

        // Act & Assert
        _sut.Screens[1].Picture.ShouldBeNull();
    }

    [Test]
    public void SelectedPeriod_ShouldChangeTheMap_WhenOtherDigimonAreThereAtNight()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        _sut.Periods.Count.ShouldBe(2);
        _sut.SelectedPeriod!.Hours.ShouldContain(12);
        _sut.DigimonMarkers.Select(marker => marker.Label.Text).ShouldBe(["Goburimon", "* Agumon *"]);

        // Act
        _sut.SelectedPeriod = _sut.Periods.Single(period => period.Hours.Contains(0));

        // Assert: the lists have the whole day.
        _sut.DigimonMarkers.Select(marker => marker.Label.Text).ShouldBe(["Weedmon", "* Agumon *"]);
        _sut.Movements.ShouldHaveSingleItem().Color.ShouldBe(_sut.DigimonMarkers[1].Label.Color);
        _sut.Andromon.IsShown.ShouldBeTrue();
        _sut.Enemies.Count.ShouldBe(2);
        _sut.Enemies.Single(enemy => enemy.IsHere).Name.ShouldBe("Weedmon");
    }

    [Test]
    public void Movements_ShouldStartAtTheDigimon_WhenItWalksAndCharges()
    {
        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert: Goburimon is in the middle of the map, and walks to the right and then to the back.
        MapPoint place = new(_sut.DigimonMarkers[0].Left, _sut.DigimonMarkers[0].Top);
        place.X.ShouldBe(_sut.MapWidth / 2, 1);
        place.Y.ShouldBe(_sut.MapHeight / 2, 1);
        _sut.Movements.Count.ShouldBe(2);
        DigimonMovement movement = _sut.Movements[0];
        _sut.DigimonMarkers.Select(marker => marker.Label.Color).ShouldBe(_sut.Movements.Select(shown => shown.Color));
        movement.Route.Count.ShouldBe(4);
        (movement.Route[0] - place).Length.ShouldBeLessThan(1);
        movement.Route[1].X.ShouldBeGreaterThan(place.X + 50);
        movement.Route[1].Y.ShouldBe(place.Y, 1);
        movement.Route[2].Y.ShouldBeLessThan(place.Y - 10);
        movement.Route[3].ShouldBe(movement.Route[1]);
        new Rect(ToPoint(movement.ChargeArea[0]), ToPoint(movement.ChargeArea[2])).Contains(ToPoint(place)).ShouldBeTrue();

        // Agumon walks in a circle around its place.
        DigimonMovement circle = _sut.Movements[1];
        circle.ChargeArea.ShouldBeEmpty();
        circle.Route[0].ShouldBe(circle.Route[^1]);
        circle.Route.Take(circle.Route.Count - 1).Average(point => point.X).ShouldBe(_sut.DigimonMarkers[1].Left, 3);
    }

    [Test]
    public void Map_ShouldLeaveOut_WhatTheUserHides()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        _sut.ItemMarkers.Count.ShouldBe(1);

        // Act & Assert
        ChangeConfig(config => config.ShowRoutes = false);
        _sut.DigimonMarkers.ShouldAllBe(marker => marker.Label.Color == null);
        _sut.Andromon.IsShown.ShouldBeFalse();
        _sut.Movements.ShouldBeEmpty();
        _sut.DigimonMarkers.Count.ShouldBe(2);

        ChangeConfig(config => config.ShowItems = config.ShowEnemies = false);
        _sut.ItemMarkers.ShouldBeEmpty();
        _sut.Items.ShouldBeEmpty();
        _sut.Enemies.ShouldBeEmpty();
        _sut.DigimonMarkers.ShouldHaveSingleItem().Label.Text.ShouldBe("* Agumon *");
    }

    [Test]
    public void Lists_ShouldLeaveOut_WhatTheUserHides()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        _sut.Labels.Labels.ShouldAllBe(label => label.IsShown);
        _sut.Items[0].Chance.ShouldNotBeEmpty();
        _sut.Enemies.SelectMany(enemy => enemy.Moves).ShouldNotBeEmpty();
        _sut.RecruitsHeader.ShouldBe("Recruits");

        // Act & Assert
        ChangeConfig(config => config.ShowItemLabels = config.ShowRecruitLabels = config.ShowResidentLabels = config.ShowEnemyLabels = false);
        _sut.Labels.Labels.ShouldNotBeEmpty();
        _sut.Labels.Labels.ShouldAllBe(label => !label.IsShown);

        ChangeConfig(config => config.ShowPercentages = false);
        _sut.Items[0].Chance.ShouldBeEmpty();

        ChangeConfig(config => config.ShowLearnableMoves = config.ShowUnlearnableMoves = false);
        _sut.Enemies.SelectMany(enemy => enemy.Moves).ShouldBeEmpty();

        ChangeConfig(config => config.ShowRecruits = false);
        _sut.Recruits.ShouldBeEmpty();
        _sut.RecruitsHeader.ShouldBeEmpty();
        _sut.DigimonMarkers.ShouldNotContain(marker => marker.Label.Text == "* Agumon *");
    }

    private static void ChangeConfig(Action<DigiRadarConfig> change)
    {
        UserConfigurationManager.ChangeDigiRadarConfig(change);
        UiThread.ProcessQueue();
    }

    private static Point ToPoint(MapPoint point) => new(point.X, point.Y);
}