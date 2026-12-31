using MemoryAccess.Disc;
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
            config.ShowItems = config.ShowRecruits = config.ShowUnrecruitedResidents = config.ShowEnemies = config.ShowRoutes = true;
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
    public void PadNumbers_ShouldPutTheScreensInOrderOfTheirNumbers()
    {
        // Act & Assert
        new[] { "Screen 10", "Screen 2B", "Top Area", "Screen 2A", "Screen 1" }.OrderBy(DigiRadarViewModelBase.PadNumbers, StringComparer.Ordinal)
            .ShouldBe(["Screen 1", "Screen 2A", "Screen 2B", "Screen 10", "Top Area"]);
    }

    [Test]
    public void OpenDisc_ShouldShowTheFirstScreen_WhenThereIsNoConnection()
    {
        // Act
        _sut.OpenDisc(_disc.Path).ShouldBeTrue();

        // Assert
        _sut.Areas.ShouldBe(["Canyon", "Forest"]);
        _sut.SelectedArea.ShouldBe("Forest");
        _sut.Screens.Select(screen => screen.Name).ShouldBe(["Screen 1", "Screen 2"]);
        _sut.SelectedScreen.ShouldBe(_sut.Screens[0]);
        _sut.Message.ShouldBeEmpty();
        _sut.CanShowCurrentScreen.ShouldBeFalse();
        _sut.ShowsLiveGame.ShouldBeFalse();
        (_sut.RecruitsHeader, _sut.ResidentsHeader, _sut.ItemsHeader, _sut.EnemiesHeader).ShouldBe(("Recruits", string.Empty, "Items", "Enemies"));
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
        (_sut.RecruitsHeader, _sut.ItemsHeader, _sut.EnemiesHeader).ShouldBe((string.Empty, string.Empty, string.Empty));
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

    [Test]
    public void HideResidents_ShouldOnlyHideTheOnesThatAreNotInTheCityYet_WhenTheUserHidesThem()
    {
        // Arrange: Betamon can still be recruited here, Tyrannomon is somewhere else in the city, and Birdramon is only there at one hour.
        string[] names = ["Agumon", "Betamon", "Tyrannomon", "Birdramon"];
        DigimonPlace place = new(3, 0, 0, [], 0, ChargeArea.None, []);
        bool[] never = new bool[24];
        ScreenDetails details = new(ScreenPicture.Empty, ScreenItems.Empty, [], names.Select(name => new DigimonSpawn(name, [1], 1, false)).ToList(), [new Recruit("Betamon", false, false)], [],
        [
            new PlacedDigimon("Agumon", place, new double[24], never),
            new PlacedDigimon("Betamon", place, new double[24], never),
            new PlacedDigimon("Birdramon", place, new double[24], never),
            new PlacedDigimon("Birdramon", place, new double[24], [true, .. never[1..]])
        ], []);

        // Act & Assert
        DigiRadarViewModelBase.HideResidents(details).ShouldBe(details);

        ChangeConfig(config => config.ShowUnrecruitedResidents = false);
        ScreenDetails result = DigiRadarViewModelBase.HideResidents(details);
        result.Residents.Select(resident => resident.Name).ShouldBe(["Betamon", "Tyrannomon", "Birdramon"]);
        result.Digimon.Select(placed => placed.Name).ShouldBe(["Betamon", "Birdramon", "Birdramon"]);
        result.Recruits.ShouldBe(details.Recruits);
    }

    private static void ChangeConfig(Action<DigiRadarConfig> change)
    {
        UserConfigurationManager.ChangeDigiRadarConfig(change);
        UiThread.ProcessQueue();
    }

    private static Point ToPoint(MapPoint point) => new(point.X, point.Y);

    [Test]
    public void SelectedPeriod_ShouldChangeNothingElse_WhenThePlaceStaysTheSame()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        PlaceOption place = _sut.SelectedPlace!;

        // Act
        _sut.SelectedPeriod = _sut.Periods[^1];

        // Assert
        _sut.SelectedPlace.ShouldBe(place);
        place.ToString().ShouldBe("Screen 1");
        _sut.Message.ShouldBeEmpty();
    }

    // The names of the first two screens and of the third one. The entrance comes first, then what has the name of the area, and then the buildings.
    [TestCase("Ancient Dino Region", "Ancient Glacial Region", "Dino Region 1", "Dino Region 2", "Glacial Region")]
    [TestCase("Drill Tunnel", "Drill Tunnel Entrance", "Entrance", "Screen 1", "Screen 2")]
    [TestCase("Lava Cave", "Drill Tunnel", "Screen 1", "Lava Cave 1", "Lava Cave 2")]
    [TestCase("Toy Mansion", "Costume House", "Toy Mansion Floor 1", "Toy Mansion Floor 2", "Costume House")]
    [TestCase("Great Canyon", "Great Canyon Bridge", "Top Area 1", "Top Area 2", "Bridge")]
    [TestCase("Great Canyon", "Great Canyon Top Area", "Top Area 1", "Top Area 2", "Top Area 3")]
    public void Places_ShouldHaveShortNamesInTheOrderOfTheWalk_WhenTheAreaHasSeveralNames(string firstName, string lastName, params string[] expected)
    {
        // Arrange
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, "Canyon\0"u8.ToArray(), System.Text.Encoding.ASCII.GetBytes(lastName + '\0'));
        FakeDisc.Change(disc.Path, "Forest\0"u8.ToArray(), System.Text.Encoding.ASCII.GetBytes(firstName + '\0'));

        // Act
        _sut.OpenDisc(disc.Path);

        // Assert
        _sut.Areas.ShouldHaveSingleItem();
        _sut.Places.Select(place => place.Name).ShouldBe(expected);
    }

    [Test]
    public void OpenDisc_ShouldTellTheViewWhatChanged_WhenAFileIsOpened()
    {
        // Arrange
        HashSet<string?> changes = [];
        _sut.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert
        changes.IsSupersetOf([nameof(_sut.HasDisc), nameof(_sut.DiscVersion), nameof(_sut.DiscPath), nameof(_sut.ShowsLiveGame), nameof(_sut.CanShowCurrentScreen), nameof(_sut.AreaHasVersions),
            nameof(_sut.SelectedPlace), nameof(_sut.VersionsHeader), nameof(_sut.Versions), nameof(_sut.Map), nameof(_sut.Periods), nameof(_sut.SelectedPeriod)]).ShouldBeTrue();
    }

    [Test]
    public void SyncScreen_ShouldBeSavedAndTellTheView_WhenTheUserChangesIt()
    {
        // Arrange
        HashSet<string?> changes = [];
        _sut.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        // Act
        _sut.SyncScreen = false;

        // Assert
        UserConfigurationManager.GetConfiguration().DigiRadarConfig.SyncScreen.ShouldBeFalse();
        changes.ShouldBe([nameof(_sut.SyncScreen), nameof(_sut.CanShowCurrentScreen)], ignoreOrder: true);
        _sut.SyncScreen = true;
        UserConfigurationManager.GetConfiguration().DigiRadarConfig.SyncScreen.ShouldBeTrue();
    }

    [Test]
    public void EmulatorChoice_ShouldTellToSelectTheEmulator_WhenThereIsNoConnection()
    {
        // Assert
        _sut.IsConnected.ShouldBeFalse();
        _sut.EmulatorChoiceButton.ShouldBe("Select emulator");
        _sut.EmulatorChoiceText.ShouldBe("Load your save, and your ROM\nis found automatically.");
    }

    [Test]
    public void UseDisc_ShouldRememberTheFile_WhenItCanBeUsed()
    {
        // Act
        _sut.UseDisc(_disc.Path).ShouldBeTrue();
        _sut.UseDisc(_disc.Path + ".missing").ShouldBeFalse();

        // Assert
        DigiRadarConfig saved = UserConfigurationManager.GetConfiguration().DigiRadarConfig;
        (saved.DiscPath, saved.UsesDiscOfEmulator).ShouldBe((_disc.Path, false));
        _sut.UnloadDisc();
    }

    [Test]
    public void Map_ShouldHaveTheShapeOfThePicture_WithEverythingInItsPlace()
    {
        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert: the picture is 256 by 128, and as large as fits.
        _sut.MapWidth.ShouldBe(_sut.MapHeight * 2, 0.001);
        _sut.MapWidth.ShouldBeGreaterThan(256);
        MapMarker item = _sut.ItemMarkers.ShouldHaveSingleItem();
        (item.Names, item.Opacity).ShouldBe(("Steak (100%)", 1));
        MapLabel label = _sut.Labels.Labels[0];
        (label.Text, label.IconLeft, label.IconTop).ShouldBe(("Steak", item.Left, item.Top));

        // The circle of Agumon is as wide as in the game, and lower than wide because the camera looks from the front.
        ScreenPicture picture = new GameDisc(_disc.Path).ReadPicture(FakeDisc.FIRST_SCREEN);
        double scale = _sut.MapWidth / 256;
        IReadOnlyList<MapPoint> circle = _sut.Movements[1].Route;
        circle[0].X.ShouldBe(picture.GetPosition(-350, 0).X * scale, 0.1);
        circle[0].Y.ShouldBe(_sut.MapHeight / 2, 0.1);
        circle.Min(point => point.X).ShouldBe(picture.GetPosition(-650, 0).X * scale, 0.5);
        circle.Min(point => point.Y).ShouldBe(picture.GetPosition(-500, 150).Y * scale, 0.5);
        circle.Max(point => point.Y).ShouldBe(picture.GetPosition(-500, -150).Y * scale, 0.5);

        ChangeConfig(config => config.ShowPercentages = false);
        _sut.ItemMarkers[0].Names.ShouldBe("Steak");
    }

    [Test]
    public void DigimonMarkers_ShouldOnlyHaveTheOneThatSaysTheMost_WhenTheScriptHasTheSameDigimonTwiceOnOneSpot()
    {
        // Arrange: Weedmon becomes an Agumon that stands still, in the place of the Agumon that walks in circles.
        using FakeDisc disc = new(isRaw: false);
        FakeDisc.Change(disc.Path, [FakeDisc.WEEDMON, 0, 2, 0, 500 & 0xFF, 500 >> 8], [FakeDisc.AGUMON, 0, 2, 0, unchecked((byte)-500), 0xFE]);
        _sut.OpenDisc(disc.Path);

        // Act
        _sut.SelectedPeriod = _sut.Periods.Single(period => period.Hours.Contains(0));

        // Assert
        _sut.DigimonMarkers.ShouldHaveSingleItem().Label.Text.ShouldBe("* Agumon *");
        _sut.Movements.ShouldHaveSingleItem().Route.ShouldNotBeEmpty();
        _sut.Spots.ShouldBeEmpty();
    }

    [Test]
    public void SelectedPeriod_ShouldStayTheSamePartOfTheDay_WhenTheUserLooksAtAnotherScreen()
    {
        // Arrange
        _sut.OpenDisc(_disc.Path);
        _sut.SelectedPeriod = _sut.Periods.Single(period => period.Hours.Contains(0));
        PeriodOption night = _sut.SelectedPeriod;

        // Act: a list without a selection changes nothing.
        _sut.SelectedPeriod = null;
        _sut.SelectedPlace = null;

        // Assert
        _sut.SelectedPeriod.ShouldBe(night);
        _sut.SelectedScreen!.Id.ShouldBe(FakeDisc.FIRST_SCREEN);

        // The other screen is the same the whole day, and back on the first one it is noon again.
        _sut.SelectedPlace = _sut.Places[1];
        _sut.SelectedPeriod!.Hours.Count.ShouldBe(24);
        _sut.SelectedVersion.ShouldBeNull();
        _sut.SelectedPlace = _sut.Places[0];
        _sut.SelectedPeriod!.Hours.ShouldContain(12);
    }

    [Test]
    public void OpenDisc_ShouldKeepTheScreen_WhenAnotherVersionOfTheGameIsOpened()
    {
        // Arrange
        using FakeDisc vice = new(digimon62: "Machinedramon");
        _sut.OpenDisc(_disc.Path);
        _sut.SelectedArea = "Canyon";

        // Act
        _sut.OpenDisc(vice.Path).ShouldBeTrue();

        // Assert
        (_sut.DiscPath, _sut.SelectedArea, _sut.SelectedScreen!.Id).ShouldBe((vice.Path, "Canyon", (byte)3));
    }

    [Test]
    public void OpenDisc_ShouldTellTheProblem_WhenTheFileIsGone()
    {
        // Act
        _sut.OpenDisc(_disc.Path + ".missing").ShouldBeFalse();

        // Assert
        _sut.DiscProblem.ShouldBe("This file can't be opened, choose another ROM.");
    }

    [Test]
    public void EmulatorChoice_ShouldFollowTheConnection()
    {
        // Act & Assert
        _sut.ShouldTellEveryChange(() => Connect(true), "connecting");
        (_sut.EmulatorChoiceButton, _sut.EmulatorChoiceText).ShouldBe(("Use emulator", "Read the map data from the ROM\nthat is open in your emulator."));

        _sut.ShouldTellEveryChange(() => Connect(false), "disconnecting");
        _sut.EmulatorChoiceButton.ShouldBe("Select emulator");
    }

    [Test]
    public void Andromon_ShouldOnlyAskForTheGame_WhenTheConnectionIsLostWithoutAFile()
    {
        // Arrange
        List<string> texts = [];
        _sut.Andromon.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(_sut.Andromon.FullText))
            {
                texts.Add(_sut.Andromon.FullText);
            }
        };

        // Act & Assert: connecting tells nothing new.
        Connect(true);
        texts.Clear();
        Connect(true);
        texts.ShouldBeEmpty();

        _sut.OpenDisc(_disc.Path);
        Connect(false);
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.ROUTES_TEXT);

        Connect(true);
        _sut.UnloadDisc();
        _sut.Andromon.Say("Something else.");
        Connect(false);
        _sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.NOT_CONNECTED_TEXT);
    }

    [Test]
    public void Residents_ShouldHaveTheirOwnList_WhenTheScreenIsInTheCity()
    {
        // Arrange: Betamon is there at night, and is not an enemy.
        using FakeDisc city = new(isRaw: false, isInCity: true);
        FakeDisc.Change(city.Path, [0x47, FakeDisc.WEEDMON, 1, 1], [0x47, FakeDisc.WEEDMON, 1, 0]);

        // Act
        _sut.OpenDisc(city.Path);
        _sut.SelectedScreen = _sut.Screens.Single(screen => screen.Id == FakeDisc.CITY_SCREEN);

        // Assert
        _sut.Residents.ShouldHaveSingleItem().Name.ShouldBe("Betamon");
        (_sut.ResidentsHeader, _sut.Message).ShouldBe(("Residents", string.Empty));
        ChangeConfig(config => config.ShowResidents = false);
        _sut.ResidentsHeader.ShouldBeEmpty();
        ChangeConfig(config => config.ShowResidents = true);
    }

    [Test]
    public void DigimonMarkers_ShouldOnlyStandStill_WhenTheyDoNotWalk()
    {
        // Act
        _sut.OpenDisc(_disc.Path);

        // Assert: nobody moves on a map without the game, so no label has to make way.
        _sut.DigimonMarkers.ShouldNotBeEmpty();
        _sut.DigimonMarkers.ShouldAllBe(marker => marker.StandsStill);
    }

    private static void Connect(bool isConnected)
    {
        EmulatorLinkEventHub.SignalEmulatorConnected(isConnected);
        UiThread.ProcessQueue();
    }
}