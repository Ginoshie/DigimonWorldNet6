using DigimonWorld.Frontend.Common.DigiRadar;
using System.Reactive.Linq;
using DigimonWorld.Frontend.Common.Constants;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using Frontend.WPF.Tests.Emulator;
using MemoryAccess;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Services;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
[Category("Emulator")]
public sealed class DigiRadarConnectedTests : ConnectedEmulatorTestBase
{
    private const int TRIGGERS_OFFSET = 0x1BDFCD;
    private const int CURRENT_SCREEN_OFFSET = 0x134DA8;

    private const byte SECOND_SCREEN = 2;

    [OneTimeTearDown]
    public void ForgetDisc()
    {
        UserConfigurationManager.DigiRadarConfig.DiscPath = null;
        UserConfigurationManager.DigiRadarConfig.UsesDiscOfEmulator = false;
        UserConfigurationManager.SaveConfiguration();
    }

    // The last test closes the emulator.
    [Test]
    [Order(1)]
    public void Disc_ShouldBeTheOneOfTheEmulator_WhenTheGameIsOpenThere()
    {
        // Arrange: a disc from an earlier time, and one with another name in the emulator.
        using FakeDisc earlier = new();
        using FakeDisc disc = new();
        UserConfigurationManager.DigiRadarConfig.DiscPath = earlier.Path;
        UserConfigurationManager.DigiRadarConfig.UsesDiscOfEmulator = true;
        Emulator.OpenDisc(disc.Path);

        // Act
        using DigiRadarViewModel sut = new();

        // Assert
        UiThread.WaitUntil(() => UserConfigurationManager.DigiRadarConfig.DiscPath == disc.Path, "the disc of the emulator is used");
        sut.HasDisc.ShouldBeTrue();
        UserConfigurationManager.GetConfiguration().DigiRadarConfig.DiscPath.ShouldBe(disc.Path);
        Emulator.CloseDisc();
        sut.UnloadDisc();
    }

    [Test]
    [Order(2)]
    public void Disc_ShouldBeTheChoiceOfTheUser_WhenConnected()
    {
        // Arrange
        using FakeDisc chosen = new();
        using FakeDisc disc = new();
        Emulator.OpenDisc(disc.Path);

        // Act & Assert: nothing is used before the user chooses.
        using DigiRadarViewModel sut = new();
        UiThread.WaitUntil(() => sut.Andromon.FullText == AndromonMapNarratorText.NO_FILE_TEXT, "Andromon asks for a choice");
        (sut.IsConnected, sut.HasDisc, sut.EmulatorChoiceButton).ShouldBe((true, false, "Use emulator"));

        // Act & Assert: the emulator.
        sut.UseEmulatorCommand.Execute(null);
        (sut.DiscPath, UserConfigurationManager.GetConfiguration().DigiRadarConfig.UsesDiscOfEmulator).ShouldBe((disc.Path, true));

        // Act & Assert: a file stays, also with the next connection.
        sut.UnloadDisc();
        (sut.HasDisc, UserConfigurationManager.GetConfiguration().DigiRadarConfig.UsesDiscOfEmulator).ShouldBe((false, false));
        sut.UseDisc(chosen.Path).ShouldBeTrue();
        using DigiRadarViewModel next = new();
        UiThread.ProcessQueue();
        next.DiscPath.ShouldBe(chosen.Path);

        // Act & Assert: then the page does not use the connection.
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, FakeDisc.FIRST_SCREEN);
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.ItemSpawns.Screen == FakeDisc.FIRST_SCREEN, "the player is on the first screen");
        next.SyncScreen = true;
        next.SelectedArea = "Canyon";
        next.ShowCurrentScreenCommand.Execute(null);
        next.SelectedArea.ShouldBe("Canyon");
        next.SelectedArea = "Forest";
        (next.IsConnected, next.ShowsLiveGame, next.CanShowCurrentScreen).ShouldBe((true, false, false));
        next.Periods.ShouldNotContain(option => option.IsNow);
        next.Recruits.Single().Details.ShouldBe("Can be recruited");
        next.SyncScreen = false;

        // Act & Assert: the emulator has nothing open.
        sut.UnloadDisc();
        Emulator.CloseDisc();
        sut.UseEmulatorCommand.Execute(null);
        sut.HasDisc.ShouldBeFalse();
        sut.Andromon.FullText.ShouldBe(AndromonMapNarratorText.NOT_FOUND_TEXT);
        sut.UnloadDisc();

        // Act & Assert: the emulator only has files open that cannot be used, a good one with another extension too.
        using FakeDisc europe = new(programName: "SLES_029.14");
        string memoryCard = Path.ChangeExtension(disc.Path, ".mcd");
        File.Copy(disc.Path, memoryCard);

        foreach (string path in new[] { europe.Path, memoryCard })
        {
            Emulator.OpenDisc(path);
            sut.UseEmulatorCommand.Execute(null);
            sut.HasDisc.ShouldBeFalse();
            Emulator.CloseDisc();
            sut.UnloadDisc();
        }

        File.Delete(memoryCard);

        // Act & Assert: the other kinds of files.
        foreach (string extension in new[] { ".img", ".ISO" })
        {
            string path = Path.ChangeExtension(disc.Path, extension);
            File.Copy(disc.Path, path);
            Emulator.OpenDisc(path);
            sut.UseEmulatorCommand.Execute(null);
            sut.DiscPath.ShouldBe(path);
            Emulator.CloseDisc();
            sut.UnloadDisc();
            File.Delete(path);
        }
    }

    [Test]
    [Order(3)]
    public void SyncScreen_ShouldShowTheScreenOfThePlayer_WhenTheyEnterAnotherOne()
    {
        // Arrange
        using FakeDisc disc = new();
        using DigiRadarViewModel sut = new();
        sut.UseDisc(disc.Path, true);
        SetScreen(FakeDisc.FIRST_SCREEN);
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.ItemSpawns.Screen == FakeDisc.FIRST_SCREEN, "the player is on the first screen");
        sut.SelectedArea = "Canyon";
        sut.CanShowCurrentScreen.ShouldBeTrue();

        // Act & Assert: the button selects the screen once.
        sut.ShowCurrentScreenCommand.Execute(null);
        sut.SelectedArea.ShouldBe("Forest");
        sut.SelectedScreen!.Id.ShouldBe(FakeDisc.FIRST_SCREEN);

        // Act & Assert: the sync follows the player.
        sut.SyncScreen = true;
        sut.CanShowCurrentScreen.ShouldBeFalse();
        SetScreen(SECOND_SCREEN);
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == SECOND_SCREEN, "the page follows the player");
        sut.SyncScreen.ShouldBeTrue();

        // Act & Assert: another choice of the user stays while the player is on the same screen, also after the next reads and when the page opens again.
        sut.SelectedArea = "Canyon";
        int reads = 0;
        using (EmulatorLinkEventHub.ItemSpawnsSynchronizedObservable.ObserveOn(SynchronizationContext.Current!).Subscribe(_ => reads++))
        {
            EmulatorLinkEventHub.SignalItemSpawnsSynchronized();
            UiThread.WaitUntil(() => reads > 0, "the page has seen the same screen again");
        }

        sut.IsShown = false;
        sut.IsShown = true;
        sut.SelectedArea.ShouldBe("Canyon");
        sut.SyncScreen.ShouldBeTrue();

        // Act & Assert: the next screen of the player is shown again.
        SetScreen(FakeDisc.FIRST_SCREEN);
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == FakeDisc.FIRST_SCREEN, "the page follows the player again");
        sut.SyncScreen.ShouldBeTrue();

        // Act & Assert: a closed page shows the screen of the player when the user comes back.
        sut.IsShown = false;
        SetScreen(SECOND_SCREEN);
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.ItemSpawns.Screen == SECOND_SCREEN, "the player is on the second screen");
        UiThread.ProcessQueue();
        sut.SelectedScreen!.Id.ShouldBe(FakeDisc.FIRST_SCREEN);
        sut.IsShown = true;
        sut.SelectedScreen!.Id.ShouldBe(SECOND_SCREEN);

        // Act & Assert: a new page starts on the screen of the player, also without the sync.
        sut.SyncScreen = false;
        using (DigiRadarViewModel next = new())
        {
            next.UnloadDisc();
            next.UseDisc(disc.Path, true);
            next.SelectedScreen!.Id.ShouldBe(SECOND_SCREEN);
        }

        sut.SyncScreen = true;
        SetScreen(FakeDisc.FIRST_SCREEN);
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == FakeDisc.FIRST_SCREEN, "the page follows the player to the first screen");

        // Act & Assert: the setting turns it off and on.
        bool isUpdated = false;
        sut.PropertyChanged += (_, e) => isUpdated |= e.PropertyName == nameof(DigiRadarViewModel.SyncScreen);
        UserConfigurationManager.ChangeDigiRadarConfig(config => config.SyncScreen = false);
        UiThread.WaitUntil(() => isUpdated, "the sync is off");
        sut.CanShowCurrentScreen.ShouldBeTrue();
        sut.SelectedArea = "Canyon";
        UserConfigurationManager.ChangeDigiRadarConfig(config => config.SyncScreen = true);
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == FakeDisc.FIRST_SCREEN, "the sync is on again");
        sut.SyncScreen = false;

        void SetScreen(byte screen) => Emulator.WriteByte(CURRENT_SCREEN_OFFSET, screen);
    }

    [Test]
    [Order(4)]
    public void Now_ShouldFollowTheGame_WhenThePlayerIsOnTheScreen()
    {
        // Arrange: Goburimon comes from its place on the disc, and has walked away from it.
        LeaveScreens();
        using FakeDisc disc = new();
        using DigiRadarViewModel sut = new();
        sut.UseDisc(disc.Path, true);
        sut.Periods.ShouldNotContain(option => option.IsNow);

        for (int slot = 0; slot < 11; slot++)
        {
            WriteGroundItem(slot, 255);
        }

        Write(0x1269DC + 40 * 32, "Steak\0"u8);
        Write(0x12CEB4 + FakeDisc.GOBURIMON * 52, "Goburimon\0"u8);
        WriteMap();
        Write(0x12F344, [0x6C, 0x57, 0x15, 0x80, 0, 0, 0, 0, 0x28, 0x58, 0x15, 0x80, 0, 0, 0, 0]);
        WriteDigimon(0x155828, 0x1E, 1050, FakeDisc.GOBURIMON);
        Emulator.WriteInt16(0x13CB50 + 0xB4, 100);
        Emulator.WriteByte(0x13CB50 + 0xBC, 3);
        // The variable with the hour.
        Emulator.WriteByte(0x1BE031 + 107, 12);
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, FakeDisc.FIRST_SCREEN);


        // Act & Assert: the page chooses it once, because another time also stays selected.
        // Until the game has loaded the screen, everyone is half transparent and the player is not shown.
        UiThread.WaitUntil(() => sut.SelectedPeriod!.IsNow && sut.DigimonMarkers.Count == 2 && sut.Player.IsShown, "the page shows the game");
        // Agumon should be there too, but the game did not place it.
        sut.DigimonMarkers.Select(marker => (marker.Label.Text, marker.Label.Opacity)).ShouldBe([("Goburimon", 1), ("* Agumon *", 0.5)]);
        sut.DigimonMarkers[0].Left.ShouldBe(sut.MapWidth * 74.5 / 128, 0.001);
        sut.Player.IsShown.ShouldBeTrue();
        DigimonMovement movement = sut.Movements.ShouldHaveSingleItem();
        movement.Route.ShouldNotBeEmpty();
        movement.ChargeArea.Count.ShouldBe(4);
        sut.DigimonMarkers.Select(marker => marker.Label.Color).ShouldBe([DigimonMovement.GetColor(0), null]);
        UiThread.WaitUntil(() => sut.Items is [{ IsHere: false }], "the ground is empty");
        sut.ItemMarkers.ShouldHaveSingleItem().Opacity.ShouldBe(0.5);
        sut.Enemies.Where(enemy => enemy.IsHere).ShouldHaveSingleItem().Name.ShouldBe("Goburimon");

        // Act & Assert: the marker moves along, and the area stays.
        IReadOnlyList<DigimonMarker> markers = sut.DigimonMarkers;
        Emulator.WriteInt16((0x1E << 16) + 0x78, 50);
        UiThread.WaitUntil(() => Math.Abs(sut.DigimonMarkers[0].Left - sut.MapWidth * 64.5 / 128) < 0.001, "Goburimon walks");
        sut.DigimonMarkers.ShouldBeSameAs(markers);
        sut.Movements.ShouldHaveSingleItem().ShouldBeSameAs(movement);

        WriteGroundItem(0, 40);
        UiThread.WaitUntil(() => sut.Items[0].IsHere, "the steak lies there");
        sut.ItemMarkers.ShouldContain(marker => marker.LiesHere && marker.Opacity == 1);

        // Act & Assert: a scene can put it in a place that the disc does not have, and then it is not missing in its own place.
        Emulator.WriteInt16(0x13CB50 + 0xA8, 300);
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.ScreenMap.Picture.Digimon.Any(digimon => digimon.ChargeArea.X == 300), "Goburimon has another place");
        EmulatorLinkEventHub.SignalScreenMapSynchronized();
        UiThread.ProcessQueue();
        sut.DigimonMarkers.Select(marker => (marker.Label.Text, marker.Label.Opacity)).ShouldBe([("Goburimon", 1), ("* Agumon *", 0.5)]);
        Emulator.WriteInt16(0x13CB50 + 0xA8, 0);

        // Act & Assert: a defeated one goes back to its place and is half transparent, without a line or area.
        Emulator.WriteByte(0x155828 + 0x34, 0);
        UiThread.WaitUntil(() => sut.DigimonMarkers.Any(marker => marker.Label is { Text: "Goburimon", Opacity: 0.5 }), "Goburimon is defeated");
        sut.Movements.ShouldBeEmpty();
        sut.Enemies.ShouldAllBe(enemy => !enemy.IsHere);

        sut.SelectedPeriod = sut.Periods.Single(period => period.Hours.Contains(0));
        sut.Player.IsShown.ShouldBeFalse();
        sut.DigimonMarkers.Select(marker => marker.Label.Text).ShouldBe(["Weedmon", "* Agumon *"]);
        sut.Items.ShouldAllBe(item => item.IsHere);
        sut.ItemMarkers.ShouldAllBe(marker => !marker.LiesHere && marker.Opacity == 1, "another time does not show what lies there right now");

        sut.SelectedArea = "Canyon";
        sut.Periods.ShouldNotContain(option => option.IsNow);
        sut.ShowCurrentScreenCommand.Execute(null);
        sut.SelectedPeriod!.IsNow.ShouldBeTrue();

        // Act & Assert: the sync goes to "Now" at once, while the game still loads the picture.
        List<string> shown = [];
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DigiRadarViewModel.SelectedPeriod) && sut.SelectedPeriod != null)
            {
                shown.Add($"{sut.SelectedScreen!.Id} {sut.SelectedPeriod}");
            }
        };
        sut.SyncScreen = true;
        Emulator.WriteByte(0x150C3C, 0);
        // An update from before the player left still waits when the new screen is already read.
        EmulatorLinkEventHub.SignalScreenMapSynchronized();
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, SECOND_SCREEN);
        SpinWait.SpinUntil(() => LiveMemoryReader.Instance.ItemSpawns.Screen == SECOND_SCREEN, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == SECOND_SCREEN, "the page follows the player");
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, FakeDisc.FIRST_SCREEN);
        UiThread.WaitUntil(() => sut.SelectedScreen!.Id == FakeDisc.FIRST_SCREEN, "the page follows the player back");
        shown.Where(period => period.StartsWith($"{FakeDisc.FIRST_SCREEN} ")).ShouldBe([$"{FakeDisc.FIRST_SCREEN} Now"]);
        sut.Player.IsShown.ShouldBeFalse();
        sut.DigimonMarkers.ShouldAllBe(marker => marker.IsGone);

        sut.SyncScreen = false;
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, SECOND_SCREEN);
        UiThread.WaitUntil(() => !sut.SelectedPeriod!.IsNow, "the player leaves");
        sut.Player.IsShown.ShouldBeFalse();
    }

    [Test]
    public void Recruits_ShouldFollowTheGame_WhenADigimonJoinsTheCityAndTheGameCloses()
    {
        // Arrange
        LeaveScreens();
        using FakeDisc disc = new();
        using DigiRadarViewModel sut = new();
        sut.UseDisc(disc.Path, true);
        UiThread.WaitUntil(() => sut.Recruits.Single().Details == "Not recruited", "the recruit is shown");
        sut.DigimonMarkers.ShouldAllBe(marker => marker.Label.Opacity == 1);

        // Act
        Emulator.WriteByte(TRIGGERS_OFFSET + FakeDisc.AGUMON_TRIGGER / 8, 1 << FakeDisc.AGUMON_TRIGGER % 8);

        // Assert
        UiThread.WaitUntil(() => sut.Recruits.Single().Details == "Recruited", "the recruit has joined");
        sut.SelectedScreen!.Id.ShouldBe(FakeDisc.FIRST_SCREEN);
        sut.DigimonMarkers.Single(marker => marker.Label.Text == "* Agumon *").Label.Opacity.ShouldBe(0.5);

        // Act & Assert: without the game it is not known who is recruited.
        Emulator.Dispose();
        UiThread.WaitUntil(() => sut.Recruits.Single().Details == "Can be recruited", "the connection is lost");
        sut.IsConnected.ShouldBeFalse();
        sut.DigimonMarkers.ShouldAllBe(marker => marker.Label.Opacity == 1);
        sut.Enemies.SelectMany(enemy => enemy.Moves).ShouldAllBe(move => move.Status == MoveStatus.Unknown);
    }

    /// <summary>To a screen that is not on the disc.</summary>
    private void LeaveScreens()
    {
        Emulator.WriteByte(CURRENT_SCREEN_OFFSET, 250);
        UiThread.WaitUntil(() => LiveMemoryReader.Instance.ItemSpawns.Screen == 250, "the player is on another screen");
    }
}