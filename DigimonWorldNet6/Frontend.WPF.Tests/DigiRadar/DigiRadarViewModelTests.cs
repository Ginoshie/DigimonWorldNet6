using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DigimonWorld.Frontend.WPF.Windows.Main.UserControls.DigiRadar;
using Frontend.WPF.Tests.Emulator;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Services;
using Shouldly;

namespace Frontend.WPF.Tests.DigiRadar;

[TestFixture]
[Category("Emulator")]
public sealed class DigiRadarViewModelTests : ConnectedEmulatorTestBase
{
    [Test]
    public void Items_ShouldFollowTheGame_WhenThePlayerEntersAScreenAndPicksUpAnItem()
    {
        // Arrange
        for (int slot = 0; slot < 11; slot++)
        {
            WriteGroundItem(slot, 255);
        }

        using DigiRadarViewModel sut = new();
        UiThread.WaitUntil(() => sut.Items.All(item => !item.IsHere), "the ground is empty");
        sut.ItemsHeader.ShouldBeEmpty();

        Write(0x1269DC + 40 * 32, "Steak\0"u8);
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        // A mushroom at 50%, then a steak that is always there.
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 110, 99, 0x19, 0, 0x0B, 0, 110, 49, 0x18, 0, 32, 0, 0x19, 0, 0x74, 69, 61, 0, 64, 0, 0x74, 40, 1, 0, 1, 0, 0xFE, 0]);
        WriteGroundItem(0, 69);
        Emulator.WriteByte(0x134DA8, 1);

        // Act & Assert
        UiThread.WaitUntil(() => sut.Items.Count == 2 && sut.Items[0].IsHere, "the items are shown");
        sut.Items.Select(item => item.Name).ShouldBe(["1x Happymushrm", "Steak"]);
        sut.Items.Select(item => item.Chance).ShouldBe(["50%", "100%"]);
        sut.Items.Select(item => item.IsHere).ShouldBe([true, false]);
        sut.ItemsHeader.ShouldBe("Items");
        sut.Message.ShouldBeEmpty();

        WriteGroundItem(1, 69);
        UiThread.WaitUntil(() => sut.Items[0].Name == "2x Happymushrm", "there is a second one");

        // The game never places this one here.
        Write(0x1269DC + 41 * 32, "Meat\0"u8);
        WriteGroundItem(1, 41);
        UiThread.WaitUntil(() => sut.Items.Count == 3, "there is another item");
        sut.Items[1].Name.ShouldBe("1x Meat");
        sut.Items[1].Chance.ShouldBeEmpty();
        WriteGroundItem(1, 255);

        WriteGroundItem(0, 255);
        UiThread.WaitUntil(() => sut.Items.Count == 2 && !sut.Items[0].IsHere, "the item is picked up");
        sut.Items.Select(item => item.Name).ShouldBe(["Steak", "Happymushrm"]);
    }

    [Test]
    public void Map_ShouldShowTheItems_WhenTheGameHasLoadedThePicture()
    {
        // Arrange: a picture of one part, seen from straight above, with one pixel per tile. A mushroom on tile 50,50 and a steak on tile 60,40.
        for (int slot = 0; slot < 11; slot++)
        {
            WriteGroundItem(slot, 255);
        }

        using DigiRadarViewModel sut = new();
        UiThread.WaitUntil(() => sut.Items.All(item => !item.IsHere), "the ground is empty");
        sut.Map.ShouldBeNull();
        ResourceDictionary resources = new() { Source = new Uri("/Frontend.WPF;component/Windows/Main/UserControls/DigiRadar/Styles/AreaTitleStyle.xaml", UriKind.Relative) };
        TextBlock title = new() { DataContext = sut, Style = (Style)resources["AreaTitleStyle"]! };
        UiThread.ProcessQueue();
        title.Margin.Left.ShouldBe(460);

        Write(0x1269DC + 40 * 32, "Steak\0"u8);
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x74, 69, 50, 0, 50, 0, 0x74, 40, 60, 0, 40, 0, 0xFE, 0]);
        WriteMap();
        Write(0x12F344, [0x6C, 0x57, 0x15, 0x80, 0, 0, 0, 0, 0x28, 0x58, 0x15, 0x80, 0x90, 0x58, 0x15, 0x80]);
        Write(0x12CEB4 + 74 * 52, "Dokunemon\0"u8);
        WriteDigimon(0x155828, 0x1E, 1050);
        WriteDigimon(0x155890, 0x1F, 30000);
        Emulator.WriteByte(0x134DA8, 2);

        // Act & Assert: the picture is made 450 / 128 times as large.
        UiThread.WaitUntil(() => sut.Map != null && sut.PossibleMarkers.Count == 2 && sut.PossibleMarkers[0].Names == "Happymushrm (100%)", "the map is shown");
        sut.MapWidth.ShouldBe(450);
        sut.MapHeight.ShouldBe(450);
        sut.PossibleMarkers.Select(marker => marker.Names).ShouldBe(["Happymushrm (100%)", "Steak (100%)"]);
        sut.PossibleMarkers.Select(marker => marker.Left).ShouldBe([64.5 * 450 / 128, 74.5 * 450 / 128], 0.001);
        sut.PossibleMarkers.Select(marker => marker.Top).ShouldBe([64.5 * 450 / 128, 54.5 * 450 / 128], 0.001);

        Emulator.WriteInt16(0x13D4EC, 60);
        Emulator.WriteInt16(0x13D4EE, 40);
        WriteGroundItem(0, 40);
        UiThread.WaitUntil(() => sut.MarkersOnScreen.Count == 1 && sut.PossibleMarkers.Count == 1, "the steak lies on its spot");
        IReadOnlyList<MapMarker> markers = sut.MarkersOnScreen;
        sut.MarkersOnScreen[0].Names.ShouldBe("Steak");
        sut.PossibleMarkers[0].Names.ShouldBe("Happymushrm (100%)");

        Write(0x155770, [0, 0, 2, 0x80]);
        Emulator.WriteInt16(0x20078, 1050);
        UiThread.WaitUntil(() => Math.Abs(sut.PlayerLeft - 74.5 * 450 / 128) < 0.001, "the player walks");
        sut.PlayerTop.ShouldBe(225);
        // The second one is outside the picture.
        sut.DigimonMarkers.ShouldHaveSingleItem().Name.ShouldBe("Dokunemon");
        sut.DigimonMarkers[0].IconPath.ShouldBe("/Frontend.WPF;component/Images/Icons/Digimon/Wild/dokunemon-icon.png");
        sut.DigimonMarkers[0].Left.ShouldBe(74.5 * 450 / 128, 0.001);
        sut.MarkersOnScreen.ShouldBeSameAs(markers);

        IReadOnlyList<DigimonMarker> digimonMarkers = sut.DigimonMarkers;
        Emulator.WriteInt16((0x1E << 16) + 0x78, 50);
        UiThread.WaitUntil(() => Math.Abs(sut.DigimonMarkers[0].Left - 64.5 * 450 / 128) < 0.001, "Dokunemon walks");
        sut.DigimonMarkers.ShouldBeSameAs(digimonMarkers);

        // The items of the next screen are there before its picture, which has a part without a place until then.
        ImageSource previousMap = sut.Map!;
        Write(0x14F084, [0, 0, 0, 0]);
        Emulator.WriteByte(0x134DA8, 20);
        UiThread.WaitUntil(() => sut.PossibleMarkers.Count == 0 && sut.MarkersOnScreen.Count == 0, "the items leave the previous picture");
        sut.Map.ShouldBeSameAs(previousMap);
        sut.Items.Count.ShouldBe(2);
        Write(0x14F084, [8, 0, 2, 0x80]);
        UiThread.WaitUntil(() => sut.PossibleMarkers.Count == 1 && sut.MarkersOnScreen.Count == 1, "the items are on the new picture");

        Emulator.WriteByte(0x150C3C, 0);
        Emulator.WriteByte(0x134DA8, 3);
        UiThread.WaitUntil(() => sut.Map == null, "the next screen is loading");
        sut.MarkersOnScreen.ShouldBeEmpty();
        sut.PossibleMarkers.ShouldBeEmpty();
        sut.DigimonMarkers.ShouldBeEmpty();
    }

    [Test]
    public void Digimon_ShouldShowWhenTheyAreHereAndWhoCanBeRecruited_WhenThePlayerEntersAScreen()
    {
        // Arrange: Kunemon from 7:00 on, and Dokunemon all day.
        using DigiRadarViewModel sut = new();
        Write(0x12CEB4 + 32 * 52, "Kunemon\0"u8);
        Write(0x12CEB4 + 74 * 52, "Dokunemon\0"u8);
        Write(0x1B1D30, [0, 0, 4, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x47, 74, 0, 1, 0x19, 0, 0x0A, 0, 107, 7, 0x18, 0, 30, 0, 0x19, 0, 0x47, 32, 1, 1, 0xFE, 0]);
        Write(0x1B9ED8, [0, 0, 6, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x1C, 0, 232, 0, 0xFE, 0]);
        Emulator.WriteByte(0x134DA8, 4);

        // Act & Assert
        UiThread.WaitUntil(() => sut.Enemies.Count == 1 && sut.Recruits.Count == 1, "the Digimon are shown");
        sut.EnemiesHeader.ShouldBe("Enemies");
        sut.Enemies[0].ShouldBe(new DigimonRow("Dokunemon", "/Frontend.WPF;component/Images/Icons/Digimon/Wild/dokunemon-icon.png", "All day", false, []));
        sut.RecruitsHeader.ShouldBe("Recruits");
        sut.Recruits[0].Name.ShouldBe("* Kunemon *");
        sut.Recruits[0].IconPath.ShouldBe("/Frontend.WPF;component/Images/Icons/Digimon/kunemon-icon.png");
        sut.Recruits[0].Details.ShouldBe("Here 7:00 - 0:00");

        Emulator.WriteByte(0x1BDFCD + 232 / 8, 1 << 232 % 8);
        UiThread.WaitUntil(() => sut.Recruits[0].Details == "Recruited", "Kunemon joins");

        // Act: on the next screen Kunemon appears in 1 of 4 cases, and Dokunemon only when it does not.
        Emulator.WriteByte(0x1BDFCD + 232 / 8, 0);
        Write(0x1B1D30, [0, 0, 7, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 100, 3, 0x19, 0, 0x08, 0, 100, 0, 0x18, 0, 32, 0, 0x19, 0, 0x47, 32, 1, 1, 0xFE, 0, 0x47, 74, 0, 1, 0xFE, 0]);
        Emulator.WriteByte(0x134DA8, 7);

        // Assert
        UiThread.WaitUntil(() => sut.Recruits[0].Details == "25% chance", "the chance of Kunemon is shown");
        sut.Enemies[0].Details.ShouldBe("75% chance");

        // Act: Dokunemon has a move, and later the partner knows it.
        Write(0x124C00, "Poison Claw\0"u8);
        Write(0x126054 + 37 * 4, [0, 0x4C, 0x12, 0x80]);
        Emulator.WriteByte(0x12CEB4 + 74 * 52 + 35, 37);
        Emulator.WriteByte(0x13CB50, 74);
        Emulator.WriteByte(0x15586C, 46);

        // Assert
        UiThread.WaitUntil(() => sut.Enemies[0].Moves.Count == 1, "the move is shown");
        sut.Enemies[0].Moves[0].ShouldBe(new EnemyMove("Dokunemon", "Poison Claw", MoveStatus.CannotLearn, 0));
        sut.Recruits[0].Moves.ShouldBeEmpty();
        Emulator.WriteByte(0x155800 + 37 / 8, 1 << 37 % 8);
        UiThread.WaitUntil(() => sut.Enemies[0].Moves[0].Status == MoveStatus.Learned, "the partner learns it");
        Emulator.WriteByte(0x155800 + 37 / 8, 0);
    }

    [Test]
    public void Digimon_ShouldFollowTheGame_WhenTheyAreReplacedOnTheSameScreen()
    {
        // Arrange: Dokunemon at night, ModokiBetamon by day.
        using DigiRadarViewModel sut = new();
        Write(0x12CEB4 + 74 * 52, "Dokunemon\0"u8);
        Write(0x12CEB4 + 83 * 52, "ModokiBetamon\0"u8);
        Write(0x1B1D30, [0, 0, 5, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x47, 74, 0, 1, 0x47, 83, 1, 1, 0xFE, 0]);
        WriteMap();
        Write(0x12F34C, [0x28, 0x58, 0x15, 0x80]);
        WriteDigimon(0x155828, 0x1E, 1050);
        Emulator.WriteByte(0x134DA8, 5);
        UiThread.WaitUntil(() => sut.Enemies.Count == 2 && sut.Enemies[0].IsHere, "Dokunemon is here");

        // Act: the player sleeps.
        Emulator.WriteByte(0x155828, 83);

        // Assert
        UiThread.WaitUntil(() => !sut.Enemies[0].IsHere && sut.Enemies[1].IsHere, "ModokiBetamon took its place");

        // Act: Kunemon can be recruited here.
        Write(0x12CEB4 + 32 * 52, "Kunemon\0"u8);
        Write(0x1B9ED8, [0, 0, 6, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x1C, 0, 232, 0, 0xFE, 0]);
        Emulator.WriteByte(0x155828, 32);
        Emulator.WriteByte(0x134DA8, 6);

        // Assert
        UiThread.WaitUntil(() => sut.DigimonMarkers.Count == 1 && sut.DigimonMarkers[0].Name == "* Kunemon *", "the recruit has stars");

        // The other tests start without a map.
        Emulator.WriteByte(0x150C3C, 0);
        Emulator.WriteByte(0x134DA8, 3);
        UiThread.WaitUntil(() => sut.Map == null, "the next screen is loading");
    }

    [Test]
    public void Residents_ShouldShowWhoCanBeHere_WhenThePlayerIsInTheCity()
    {
        // Arrange: Whamon all day, Andromon in 1 of 4 cases, and Betamon only when it is recruited.
        using DigiRadarViewModel sut = new();
        Write(0x12CEB4 + 146 * 52, "Whamon\0"u8);
        Write(0x12CEB4 + 160 * 52, "Andromon\0"u8);
        Write(0x12CEB4 + 4 * 52, "Betamon\0"u8);
        Write(0x1B1D30, [0, 0, 168, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x47, 146, 0, 0, 0x24, 0, 110, 3, 0x19, 0, 0x08, 0, 110, 0, 0x18, 0, 34, 0, 0x19, 0, 0x47, 160, 1, 0, 0x19, 0, 0, 0, 204, 0, 0x18, 0, 50, 0, 0x19, 0, 0x47, 4, 2, 0, 0xFE, 0]);
        Emulator.WriteByte(0x134DA8, 168);

        // Act & Assert
        UiThread.WaitUntil(() => sut.Residents.Count == 2, "the residents are shown");
        sut.ResidentsHeader.ShouldBe("Residents");
        sut.Residents.Select(resident => resident.Name).ShouldBe(["Whamon", "Andromon"]);
        sut.Residents.Select(resident => resident.Details).ShouldBe(["All day", "25% chance"]);
        sut.Enemies.ShouldBeEmpty();

        // Act: Whamon is on the map, and the user hides the residents.
        WriteMap();
        Write(0x12F34C, [0x28, 0x58, 0x15, 0x80, 0, 0, 0, 0]);
        WriteDigimon(0x155828, 0x1E, 1050);
        Emulator.WriteByte(0x155828, 146);
        Emulator.WriteByte(0x134DA8, 169);
        Emulator.WriteByte(0x1B1D32, 169);
        UiThread.WaitUntil(() => sut.DigimonMarkers.Count == 1 && sut.DigimonMarkers[0].Name == "Whamon" && sut.Residents.Count == 2, "Whamon is on the map");

        try
        {
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowResidents = false);

            // Assert
            UiThread.WaitUntil(() => sut.Residents.Count == 0, "the residents are hidden");
            sut.ResidentsHeader.ShouldBeEmpty();
            sut.DigimonMarkers.ShouldBeEmpty();
            sut.Message.ShouldBeEmpty();
        } finally
        {
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowResidents = true);
        }

        UiThread.WaitUntil(() => sut.Residents.Count == 2, "the residents are back");
        Emulator.WriteByte(0x150C3C, 0);
        Emulator.WriteByte(0x134DA8, 3);
        UiThread.WaitUntil(() => sut.Residents.Count == 0 && sut.Map == null, "the player leaves the city");
        sut.ResidentsHeader.ShouldBeEmpty();
    }

    [Test]
    public void Settings_ShouldHideTheirPartOfThePage_WhenTheUserTurnsThemOff()
    {
        // Arrange: a mushroom at 50%, Dokunemon with a move as an enemy in 3 of 4 cases, and Kunemon as a recruit. Both Digimon are on the map.
        for (int slot = 0; slot < 11; slot++)
        {
            WriteGroundItem(slot, 255);
        }

        using DigiRadarViewModel sut = new();
        Write(0x1269DC + 69 * 32, "Happymushrm\0"u8);
        Write(0x12CEB4 + 32 * 52, "Kunemon\0"u8);
        Write(0x12CEB4 + 74 * 52, "Dokunemon\0"u8);
        Write(0x124C00, "Poison Claw\0"u8);
        Write(0x126054 + 37 * 4, [0, 0x4C, 0x12, 0x80]);
        Emulator.WriteByte(0x12CEB4 + 74 * 52 + 35, 37);
        Emulator.WriteByte(0x13CB50, 74);
        Emulator.WriteByte(0x15586C, 46);
        Emulator.WriteByte(0x155800 + 37 / 8, 0);
        Write(0x1B1D30, [0, 0, 8, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 100, 3, 0x19, 0, 0x08, 0, 100, 0, 0x18, 0, 32, 0, 0x19, 0, 0x47, 32, 1, 1, 0xFE, 0, 0x47, 74, 0, 1, 0xFE, 0]);
        Write(0x1B9ED8, [0, 0, 0xFE, 0, 10, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0x24, 0, 110, 99, 0x19, 0, 0x0B, 0, 110, 49, 0x18, 0, 32, 0, 0x19, 0, 0x74, 69, 50, 0, 50, 0, 0x1C, 0, 232, 0, 0xFE, 0]);
        WriteMap();
        Write(0x12F34C, [0x28, 0x58, 0x15, 0x80, 0x90, 0x58, 0x15, 0x80]);
        WriteDigimon(0x155828, 0x1E, 1050);
        WriteDigimon(0x155890, 0x1F, 1050);
        Emulator.WriteByte(0x155890, 32);
        Emulator.WriteByte(0x134DA8, 8);

        try
        {
            UiThread.WaitUntil(() => sut.PossibleMarkers.Count == 1 && sut.DigimonMarkers.Count == 2 && sut.Recruits.Count == 1 && sut.Enemies.Count == 1 && sut.Enemies[0].Moves.Count == 1, "everything is shown");
            sut.PossibleMarkers[0].Names.ShouldBe("Happymushrm (50%)");
            sut.Enemies[0].Details.ShouldBe("75% chance");

            // Both stand on the same spot, so the second name is below the first.
            sut.DigimonMarkers[0].NameTop.ShouldBe(sut.DigimonMarkers[0].Top + 17);
            sut.DigimonMarkers[1].NameTop.ShouldBe(sut.DigimonMarkers[0].NameTop + 17);
            Write(0x155770, [0, 0, 2, 0x80]);
            Emulator.WriteInt16(0x20078, 1050);
            UiThread.WaitUntil(() => sut.PlayerOpacity < 1, "the player stands in front of them");
            Emulator.WriteInt16(0x20078, -1050);
            UiThread.WaitUntil(() => sut.PlayerOpacity == 1, "the player walks away");

            // Act & Assert
            sut.PlayerIsShown.ShouldBeTrue();
            sut.NamesAreShown.ShouldBeTrue();
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowPlayer = false);
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowNames = false);
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowPercentages = false);
            UiThread.WaitUntil(() => sut.Items[0].Chance.Length == 0, "the percentages are hidden");
            sut.PlayerIsShown.ShouldBeFalse();
            sut.NamesAreShown.ShouldBeFalse();
            sut.DigimonMarkers.Count.ShouldBe(2);
            sut.PossibleMarkers[0].Names.ShouldBe("Happymushrm");
            sut.Enemies[0].Details.ShouldBe("Sometimes here");
            sut.Recruits[0].Details.ShouldBe("Sometimes here");

            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowLearnableMoves = false);
            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowItems = false);
            UiThread.WaitUntil(() => sut.Items.Count == 0, "the items are hidden");
            sut.ItemsHeader.ShouldBeEmpty();
            sut.PossibleMarkers.ShouldBeEmpty();
            sut.Enemies[0].Moves.Count.ShouldBe(1);

            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowUnlearnableMoves = false);
            UiThread.WaitUntil(() => sut.Enemies[0].Moves.Count == 0, "the moves are hidden");

            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowEnemies = false);
            UiThread.WaitUntil(() => sut.Enemies.Count == 0, "the enemies are hidden");
            sut.EnemiesHeader.ShouldBeEmpty();
            sut.DigimonMarkers.ShouldHaveSingleItem().Name.ShouldBe("* Kunemon *");

            UserConfigurationManager.ChangeDigiRadarConfig(config => config.ShowRecruits = false);
            UiThread.WaitUntil(() => sut.Recruits.Count == 0, "the recruits are hidden");
            sut.RecruitsHeader.ShouldBeEmpty();
            sut.DigimonMarkers.ShouldBeEmpty();
            sut.Message.ShouldBeEmpty();
        } finally
        {
            UserConfigurationManager.ChangeDigiRadarConfig(config =>
            {
                config.ShowPlayer = config.ShowItems = config.ShowRecruits = config.ShowEnemies = true;
                config.ShowNames = config.ShowPercentages = config.ShowLearnableMoves = config.ShowUnlearnableMoves = true;
            });
        }

        // The other tests start without a map.
        Emulator.WriteByte(0x150C3C, 0);
        Emulator.WriteByte(0x134DA8, 3);
        UiThread.WaitUntil(() => sut.Map == null, "the next screen is loading");
    }

    /// <summary>A picture of one part, seen from straight above.</summary>
    private void WriteMap()
    {
        Emulator.WriteInt16(0x136F84, 4096);
        Emulator.WriteInt16(0x136F84 + 10, -4096);
        Emulator.WriteInt16(0x136F84 + 28, 1000);
        Emulator.WriteInt16(0x134ED4, 10);
        Write(0x150C70, [8, 0, 1, 0x80]);
        Write(0x14F084, [8, 0, 2, 0x80]);
        Emulator.WriteByte(0x150C3C, 1);
        Emulator.WriteByte(0x150C3D, 1);
        Write(0x10000, [1, 0, 1, 0, 3]);
    }

    private void WriteDigimon(int character, byte model, short x)
    {
        Write(character, [74, 0, 0, 0, 0, 0, model, 0]);
        Emulator.WriteByte(character + 0x34, 1);
        Emulator.WriteInt16((model << 16) + 0x78, x);
    }

    private void WriteGroundItem(int slot, byte item) => Emulator.WriteByte(0x13D4E8 + slot * 16, item);

    private void Write(int offset, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            Emulator.WriteByte(offset++, value);
        }
    }
}