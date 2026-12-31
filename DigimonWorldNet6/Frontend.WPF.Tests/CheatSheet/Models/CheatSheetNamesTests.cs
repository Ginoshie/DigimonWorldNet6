using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.CheatSheet.Models;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class CheatSheetNamesTests
{
    private CheatSheetViewModel _sut = null!;

    [SetUp]
    public void SetUp()
    {
        UiThread.Initialize();
        _sut = new CheatSheetViewModel();
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        SynchronizationContext.SetSynchronizationContext(null);
    }

    [Test]
    public void Values_ShouldEachHaveTheirOwnLabel()
    {
        // Arrange
        (string Property, string Label)[] expected =
        [
            (nameof(CheatSheetViewModel.TamerLevel), "Level"),
            (nameof(CheatSheetViewModel.TamerBits), "Bits"),
            (nameof(CheatSheetViewModel.TamerMeritPoints), "Merit Points"),
            (nameof(CheatSheetViewModel.TechnicalRng), "RNG"),
            (nameof(CheatSheetViewModel.TechnicalAgeInDays), "Age (days)"),
            (nameof(CheatSheetViewModel.TechnicalEvolutionAgeInHours), "Evolution Age (h)"),
            (nameof(CheatSheetViewModel.TechnicalUpgradeCounterHp), "Upgrade HP"),
            (nameof(CheatSheetViewModel.TechnicalUpgradeCounterMp), "Upgrade MP"),
            (nameof(CheatSheetViewModel.TechnicalUpgradeCounterOffense), "Upgrade Offense"),
            (nameof(CheatSheetViewModel.TechnicalUpgradeCounterDefense), "Upgrade Defense"),
            (nameof(CheatSheetViewModel.TechnicalUpgradeCounterSpeed), "Upgrade Speed"),
            (nameof(CheatSheetViewModel.TechnicalGoldenPoopEnabled), "Golden Poop Enabled"),
            (nameof(CheatSheetViewModel.WorldYear), "Year"),
            (nameof(CheatSheetViewModel.WorldDay), "Day"),
            (nameof(CheatSheetViewModel.WorldHour), "Hour"),
            (nameof(CheatSheetViewModel.WorldMinute), "Minute"),
            (nameof(CheatSheetViewModel.StatOffense), "Offense"),
            (nameof(CheatSheetViewModel.StatDefense), "Defense"),
            (nameof(CheatSheetViewModel.StatSpeed), "Speed"),
            (nameof(CheatSheetViewModel.StatBrains), "Brains"),
            (nameof(CheatSheetViewModel.StatHp), "HP"),
            (nameof(CheatSheetViewModel.StatMp), "MP"),
            (nameof(CheatSheetViewModel.StatCurrentHp), "Current HP"),
            (nameof(CheatSheetViewModel.StatCurrentMp), "Current MP"),
            (nameof(CheatSheetViewModel.ProfileWeight), "Weight"),
            (nameof(CheatSheetViewModel.ProfileLives), "Lives"),
            (nameof(CheatSheetViewModel.CombatFinisherGoal), "Finisher Goal"),
            (nameof(CheatSheetViewModel.CombatFinisherProgress), "Finisher Progress"),
            (nameof(CheatSheetViewModel.CombatPoisonTimer), "Poison Timer"),
            (nameof(CheatSheetViewModel.CombatConfusedTimer), "Confused Timer"),
            (nameof(CheatSheetViewModel.CombatStunTimer), "Stun Timer"),
            (nameof(CheatSheetViewModel.CombatFlattenTimer), "Flatten Timer"),
            (nameof(CheatSheetViewModel.CombatFlattenAttackTimer), "Flatten Attack Timer"),
            (nameof(CheatSheetViewModel.CombatCooldown), "Cooldown"),
            (nameof(CheatSheetViewModel.CombatDumbTimer), "Dumb Timer"),
            (nameof(CheatSheetViewModel.CombatStatusEffects), "Status Effects"),
            (nameof(CheatSheetViewModel.InventorySize), "Inventory Size"),
            (nameof(CheatSheetViewModel.CarePoopLevel), "Poop Level"),
            (nameof(CheatSheetViewModel.CareVirusBar), "Virus Bar"),
            (nameof(CheatSheetViewModel.CarePoopingTimer), "Pooping Timer"),
            (nameof(CheatSheetViewModel.CareEnergyLevel), "Energy Level"),
            (nameof(CheatSheetViewModel.CareHungryTimer), "Hungry Timer"),
            (nameof(CheatSheetViewModel.CareStarvationTimer), "Starvation Timer"),
            (nameof(CheatSheetViewModel.CareLifespan), "Lifespan"),
            (nameof(CheatSheetViewModel.ConditionTiredness), "Tiredness"),
            (nameof(CheatSheetViewModel.ConditionHappiness), "Happiness"),
            (nameof(CheatSheetViewModel.ConditionDiscipline), "Discipline"),
            (nameof(CheatSheetViewModel.ConditionCareMistakes), "Care Mistakes"),
            (nameof(CheatSheetViewModel.ConditionBattles), "Battles")
        ];

        // Act & Assert
        expected.Select(value => (value.Property, (string)((dynamic)typeof(CheatSheetViewModel).GetProperty(value.Property)!.GetValue(_sut)!).Label)).ShouldBe(expected);
        _sut.ConditionFlags.Select(flag => flag.Label).ShouldBe(["Sleepy", "Tired", "Hungry", "Poopy", "Unhappy", "Injured", "Sick"]);
    }

    private static IEnumerable<TestCaseData> Techniques()
    {
        yield return new TestCaseData("Fire", new[] { "1. Fire Tower", "2. Prominence Beam", "3. Spit Fire", "4. Red Inferno", "5. Magma Bomb", "6. Heat Laser", "7. Infinity Burn", "8. Meltdown" });
        yield return new TestCaseData("Battle", new[] { "1. Tremar", "2. Muscle Charge", "3. War Cry", "4. Sonic Jab", "5. Dynamite Kick", "6. Counter", "7. Megaton Punch", "8. Buster Dive" });
        yield return new TestCaseData("Air", new[] { "1. Thunder Justice", "2. Spinning Shot", "3. Electric Cloud", "4. Megalo Spark", "5. Static Elect", "6. Wind Cutter", "7. Confused Storm", "8. Hurricane" });
        yield return new TestCaseData("Earth", new[] { "1. Poison Powder", "2. Bug", "3. Mass Morph", "4. Insect Plague", "5. Charm Perfume", "6. Poison Claw", "7. Danger Sting", "8. Green Trap" });
        yield return new TestCaseData("Ice", new[] { "1. Giga Freeze", "2. Ice Statue", "3. Winter Blast", "4. Ice Needle", "5. Water Blit", "6. Aqua Magic", "7. Aurora Freeze", "8. Tear Drop" });
        yield return new TestCaseData("Mech", new[] { "1. Power Crane", "2. All Range Beam", "3. Metal Sprinter", "4. Pulse Laser", "5. Delete Program", "6. DG Dimension", "7. Full Potential", "8. Reverse Program" });
        yield return new TestCaseData("Filth", new[] { "1. Odor Spray", "2. Poop Spd Toss", "3. Big Poop Toss", "4. Big Rnd Toss", "5. Poop Rnd Toss", "6. Rnd Spd Toss", "7. Horizontal Kick", "8. Ultimate Poop Hell" });
    }

    [TestCaseSource(nameof(Techniques))]
    public void Techniques_ShouldBeInTheOrderOfTheGame(string type, string[] expected)
    {
        // Act
        TechniqueCategoryViewModel group = _sut.TechniqueGroups.Single(group => group.Name == type);

        // Assert
        group.Techniques.Select(technique => technique.Label).ShouldBe(expected);
        group.LearnTooltip.ShouldBe($"Learns every {type} technique.");
        group.ForgetTooltip.ShouldBe($"Forgets every {type} technique.");
        group.ToggleTooltip.ShouldBe($"Click to learn or forget every {type} technique.");
    }

    [Test]
    public void Zones_ShouldBeDividedOverBothColumns_FromTheLargest()
    {
        // Act & Assert
        GetZones(_sut.RecruitmentZonesLeft).ShouldBe([("Native Forest", 7), ("Tropical Jungle", 5), ("Random Encounters", 3), ("Factorial Town", 3), ("Beetle Land", 2), ("Drill Tunnel", 2), ("Misty Trees", 2), ("Toy Town", 1)]);
        GetZones(_sut.RecruitmentZonesRight).ShouldBe([("Freezeland", 6), ("Gear Savanna", 5), ("Mt. Infinity", 4), ("Great Canyon", 3), ("File City", 2), ("Mt. Panorama", 2), ("Moving Encounters", 2), ("Greylord Mansion", 1)]);
        _sut.RecruitmentZonesLeft[0].ToggleTooltip.ShouldBe("Click to recruit or clear everyone in Native Forest.");

        static IEnumerable<(string, int)> GetZones(IEnumerable<RecruitmentZoneViewModel> zones) => zones.Select(zone => (zone.Name, zone.Recruitments.Count));
    }

    /// <summary>The names are exactly those of the American version of the game, with its abbreviations and mistakes.</summary>
    [Test]
    public void Items_ShouldHaveTheNameOfTheGame()
    {
        // Arrange
        string[] expected =
        [
            "None", "sm.recovery", "med.recovery", "lrg.recovery", "sup.recovery", "MP Floppy", "Medium MP", "Large MP", "Double flop", "Various",
            "Omnipotent", "Protection", "Restore", "Sup.restore", "Bandage", "Medicine", "Off. Disk", "Def. Disk", "Hispeed dsk", "Omni Disk",
            "S.Off.disk", "S.Def.disk", "S.speed.disk", "Auto Pilot", "Off. Chip", "Def. Chip", "Brain Chip", "Quick Chip", "HP Chip", "MP Chip",
            "DV Chip A", "DV Chip D", "DV Chip E", "Port. potty", "Trn. manual", "Rest pillow", "Enemy repel", "Enemy bell", "Health shoe", "Meat",
            "Giant Meat", "Sirloin", "Supercarrot", "Hawk radish", "Spiny green", "Digimushrm", "Ice mushrm", "Deluxmushrm", "Digipine", "Blue apple",
            "Red Berry", "Gold Acorn", "Big Berry", "Sweet Nut", "Super veggy", "Pricklypear", "Orange bana", "Power fruit", "Power Ice", "Speed Leaf",
            "Sage Fruit", "Muscle Yam", "Calm berry", "Digianchovy", "Digisnapper", "DigiTrout", "Black trout", "Digicatfish", "Digiseabass",
            "Moldy Meat", "Happymushrm", "Chain melon", "Grey Claws", "Fireball", "Flamingwing", "Iron Hoof", "Mono Stone", "Steel drill", "White Fang",
            "Black Wing", "Spike Club", "Flamingmane", "White Wing", "Torn tatter", "Electo ring", "Rainbowhorn", "Rooster", "Unihorn", "Horn helmet",
            "Scissor jaw", "Fertilizer", "Koga laws", "Waterbottle", "North Star", "Red Shell", "Hard Scale", "Bluecrystal", "Ice crystal",
            "Hair grower", "Sunglasses", "Metal part", "Fatal Bone", "Cyber part", "Mega Hand", "Silver ball", "Metal armor", "Chainsaw", "Small spear",
            "X Bandage", "Ray Gun", "Gold banana", "Mysty Egg", "Red Ruby", "Beetlepearl", "Coral charm", "Moon mirror", "Blue Flute", "old fishrod",
            "Amazing rod", "Leomonstone", "Mansion key", "Gear", "Rain Plant", "Steak", "Frig Key", "AS Decoder", "Giga Hand", "Noble Mane",
            "Metalbanana"
        ];

        // Act & Assert
        InventoryItemCatalog.Items.Select(item => item.Name).ShouldBe(expected);
        InventoryItemCatalog.Items.Select(item => item.Id).ShouldBe(Enumerable.Range(0, 128).Prepend(255));
    }

    [TestCase("Recruitment", 0)]
    [TestCase("Techniques", 1)]
    [TestCase("Digimon", 2)]
    [TestCase("Technical", 3)]
    [TestCase("Tamer", 4)]
    [TestCase("Combat", 5)]
    public void SelectSectionCommand_ShouldOnlySelectThatSection_WhenExecuted(string section, int index)
    {
        // Arrange
        _sut.IsRecruitmentSelected.ShouldBeTrue();
        _sut.SelectSectionCommand.Execute(section == "Tamer" ? "Combat" : "Tamer");

        List<string?> told = [];
        _sut.PropertyChanged += (_, args) => told.Add(args.PropertyName);

        // Act
        _sut.SelectSectionCommand.Execute(section);

        // Assert
        new[] { _sut.IsRecruitmentSelected, _sut.IsTechniquesSelected, _sut.IsDigimonSelected, _sut.IsTechnicalSelected, _sut.IsTamerSelected, _sut.IsCombatSelected }
            .ShouldBe(Enumerable.Range(0, 6).Select(other => other == index));
        told.ShouldBe([nameof(_sut.IsRecruitmentSelected), nameof(_sut.IsTechniquesSelected), nameof(_sut.IsDigimonSelected), nameof(_sut.IsTechnicalSelected), nameof(_sut.IsTamerSelected), nameof(_sut.IsCombatSelected)], ignoreOrder: true);
    }

    [Test]
    public void Options_ShouldShowTheirNameAndNumber()
    {
        // Assert
        new EvolveTargetOption(5, "Greymon").ToString().ShouldBe("Greymon (5)");
        InventorySlotViewModel slot = new(7, () => 0, _ => { }, () => 0, _ => { });
        (slot.ItemType.Label, slot.ItemAmount.Label).ShouldBe(("Slot 7 Type", "Slot 7 Amount"));
    }
}