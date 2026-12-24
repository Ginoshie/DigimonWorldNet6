using System.Collections.Generic;
using DigimonWorld.Frontend.Common.Constants;
using Text = DigimonWorld.Frontend.Common.Constants.ShellmonDigiWikiNarratorText;

namespace DigimonWorld.Frontend.Common.DigiWiki;

/// <summary>The chapters and topics of the Digi-Wiki in menu order. The image paths are relative to the folder a frontend serves the shared images from.</summary>
public static class WikiCatalog
{
    public static IReadOnlyList<WikiChapterInfo> Chapters { get; } =
    [
        new(WikiChapter.TamerMechanics, "Tamer Mechanics", "Images/Icons/Menu/tamer-menu1.png"),
        new(WikiChapter.Conditions, "Conditions", "Images/Icons/Emotions/Sick/sick-condition.png"),
        new(WikiChapter.Combat, "Combat", "Images/Icons/Combat/combat-emotion.png")
    ];

    public static IReadOnlyList<WikiTopic> Topics { get; } =
    [
        new("praising", "Praising", "Images/Icons/Menu/praise-menu1.png", WikiChapter.TamerMechanics, Text.PraisingWiki.WIKI_TEXT, Text.PraisingWiki.SHELL_FACTS,
            [new("Images/Icons/Menu/menu.jpg", "The game menu", Text.PraisingWiki.PRAISING_MENU_ACTION)],
            [new("Guide: Praising", Url.GUIDE_PRAISING_CHAPTER)]),

        new("scolding", "Scolding", "Images/Icons/Menu/scold-menu1.png", WikiChapter.TamerMechanics, Text.ScoldingWiki.WIKI_TEXT, Text.ScoldingWiki.SHELL_FACTS,
            [new("Images/Icons/Menu/menu.jpg", "The game menu", Text.ScoldingWiki.SCOLDING_MENU_ACTION)],
            [new("Guide: Scolding", Url.GUIDE_SCOLDING_CHAPTER)]),

        new("food", "Food & Energy", "Images/Icons/Items/Food/giant-meat-icon.png", WikiChapter.TamerMechanics, Text.FoodWiki.WIKI_TEXT, Text.FoodWiki.SHELL_FACTS,
            [
                new(Media("FoodTopic", "digishroom-overworld.jpg"), "A mushroom in the overworld", Text.FoodWiki.MUSHROOM_OVERWORLD),
                new(Media("FoodTopic", "meat-farm.jpg"), "The meat farm", Text.FoodWiki.MEAT_FARM_OVERWORLD)
            ],
            [new("Guide: Food", Url.GUIDE_FOOD_CHAPTER), new("Guide: Hungry", Url.GUIDE_HUNGRY_CHAPTER), new("Excel: Digimon Raise", Url.DIGIMON_RAISE_DATA_SHEET)]),

        new("weight", "Weight", "Images/Icons/Labels/weight-label.png", WikiChapter.TamerMechanics, Text.WeightWiki.WIKI_TEXT, Text.WeightWiki.SHELL_FACTS,
            [
                new(Media("WeightTopic", "profile-section-screen.jpg"), "The profile section of the status screen", Text.WeightWiki.WEIGHT_SCREEN),
                new("Images/Icons/Items/Food/big-berry.png", "Big Berry", Text.WeightWiki.BIG_BERRY),
                new("Images/Icons/Items/Food/pricklypear.png", "Pricklypear", Text.WeightWiki.PRICKLY_PEAR),
                new("Images/Icons/Items/Food/steak.png", "Steak", Text.WeightWiki.STEAK),
                new("Images/Icons/Items/Food/chain-melon.png", "Chain Melon", Text.WeightWiki.CHAIN_MELON),
                new("Images/Icons/Items/Food/moldy-meat.png", "Moldy Meat", Text.WeightWiki.MOLDY_MEAT),
                new("Images/Icons/Items/Food/digicatfish.png", "Digicatfish", Text.WeightWiki.DIGICATFISH),
                new("Images/Icons/Items/Food/digiseabass.png", "Digiseabass", Text.WeightWiki.DIGISEABASS),
                new("Images/Icons/Items/Food/black-trout.png", "Black Trout", Text.WeightWiki.BLACK_TROUT),
                new("Images/Icons/Items/Food/gold-acorn.png", "Golden Acorn", Text.WeightWiki.GOLD_ACORN)
            ],
            [new("Guide: Weight", Url.GUIDE_WEIGHT_CHAPTER), new("Excel: Digimon Raise", Url.DIGIMON_RAISE_DATA_SHEET), new("Excel: Food", Url.FOOD_DATA_SHEET)]),

        new("poop", "Poop", "Images/Icons/Emotions/Poop/vir-icon.png", WikiChapter.TamerMechanics, Text.PoopWiki.WIKI_TEXT, Text.PoopWiki.SHELL_FACTS,
            [
                new(Media("PoopTopic", "toilet-file-city.png"), "The toilet in File City", Text.PoopWiki.TOILET_FILE_CITY),
                new(Media("PoopTopic", "port.potty-shop.png"), "The Port.potty in the shop", Text.PoopWiki.PORTPOTTY_SHOP)
            ],
            [new("Guide: Pooping", Url.GUIDE_POOPING_CHAPTER), new("YT: Disc. and pooping", Url.YOUTUBE_DISC_AND_POOPING_CLIP)]),

        new("lifespan", "Lifespan", "Images/Icons/Labels/age-label.png", WikiChapter.TamerMechanics, Text.AgeWiki.WIKI_TEXT, Text.AgeWiki.SHELL_FACTS,
            [
                new(Media("AgeTopic", "profile-section-screen.jpg"), "The profile section of the status screen", Text.AgeWiki.AGE_SCREEN),
                new(Media("AgeTopic", "happiness-threshold-age-reduction.jpg"), "The happiness thresholds for lifespan reduction", Text.AgeWiki.HAPPINESS_THRESHOLDS)
            ],
            [new("Guide: Lifespan", Url.GUIDE_LIFESPAN_CHAPTER), new("YT: Lifespan part 1", Url.YOUTUBE_LIFESPAN_PART_ONE_CLIP), new("YT: Lifespan part 2", Url.YOUTUBE_LIFESPAN_PART_TWO_CLIP)]),

        new("tiredness", "Tiredness", "Images/Icons/Emotions/Tiredness/tired.png", WikiChapter.TamerMechanics, Text.TirednessWiki.WIKI_TEXT, Text.TirednessWiki.SHELL_FACTS,
            [
                new(Media("TirednessTopic", "drimogemon-carry-dirt.jpg"), "Carrying dirt for Drimogemon", Text.TirednessWiki.DRIMOGEMON_CARRY_DIRT_QUEST),
                new(Media("TirednessTopic", "training-area.jpg"), "The training area", Text.TirednessWiki.TRAINING_GYM)
            ],
            [new("Guide: Tiredness", Url.GUIDE_TIREDNESS_CHAPTER), new("Guide: Tired", Url.GUIDE_TIRED_CHAPTER)]),

        new("sleep", "Sleep", "Images/Icons/Menu/sleep-menu1.png", WikiChapter.TamerMechanics, Text.SleepWiki.WIKI_TEXT, Text.SleepWiki.SHELL_FACTS,
            [new(Media("SleepTopic", "profile-section.jpg"), "The profile section of the status screen", Text.SleepWiki.SLEEPING_SCHEDULE, IsWide: true)],
            [new("Guide: Sleeping", Url.GUIDE_SLEEPING_CHAPTER)]),

        new("area-preference", "Area Preference", "Images/Icons/Emotions/Area Preference/prefered.png", WikiChapter.TamerMechanics, Text.AreaPreferenceWiki.WIKI_TEXT, Text.AreaPreferenceWiki.SHELL_FACTS,
            [
                HappinessBar("positive-disliked", "Positive happiness, disliked area"),
                HappinessBar("negative-disliked", "Negative happiness, disliked area"),
                HappinessBar("positive-liked", "Positive happiness, liked area"),
                HappinessBar("negative-liked", "Negative happiness, liked area")
            ],
            [new("Guide: Area preference", Url.GUIDE_AREA_PREFERENCE_CHAPTER)]),

        new("hungry", "Hungry", "Images/Icons/Emotions/Food/hungry-condition.png", WikiChapter.Conditions, Text.HungryWiki.WIKI_TEXT, Text.HungryWiki.SHELL_FACTS,
            [
                new(Media("HungryTopic", "hungry-condition-screen.jpg"), "Hungry on the status screen", Text.HungryWiki.HUNGER_SCREEN),
                new(Media("HungryTopic", "hungry-condition-overworld.jpg"), "Hungry in the overworld", Text.HungryWiki.HUNGER_OVERWORLD)
            ],
            [new("Guide: Food", Url.GUIDE_FOOD_CHAPTER), new("Guide: Hungry", Url.GUIDE_HUNGRY_CHAPTER)]),

        new("poopy", "Poopy", "Images/Icons/Emotions/Poop/poopy-condition1.png", WikiChapter.Conditions, Text.PoopyWiki.WIKI_TEXT, Text.PoopyWiki.SHELL_FACTS,
            [
                new(Media("PoopyTopic", "pooping-condition-screen.jpg"), "Poopy on the status screen", Text.PoopyWiki.POOPING_SCREEN),
                new(Media("PoopyTopic", "pooping-condition-overworld.jpg"), "Poopy in the overworld", Text.PoopyWiki.POOPING_OVERWORLD)
            ],
            [new("Guide: Pooping", Url.GUIDE_POOPING_CHAPTER), new("Guide: Poopy", Url.GUIDE_POOPY_CHAPTER), new("YT: Disc. and pooping", Url.YOUTUBE_DISC_AND_POOPING_CLIP)]),

        new("tired", "Tired", "Images/Icons/Emotions/Tiredness/tired-condition.png", WikiChapter.Conditions, Text.TiredWiki.WIKI_TEXT, Text.TiredWiki.SHELL_FACTS,
            [
                new(Media("TiredTopic", "tired-condition-screen.jpg"), "Tired on the status screen", Text.TiredWiki.TIRED_SCREEN),
                new(Media("TiredTopic", "tired-condition-overworld.jpg"), "Tired in the overworld", Text.TiredWiki.TIRED_OVERWORLD)
            ],
            [new("Guide: Tiredness", Url.GUIDE_TIREDNESS_CHAPTER), new("Guide: Tired", Url.GUIDE_TIRED_CHAPTER)]),

        new("sleepy", "Sleepy", "Images/Icons/Emotions/Sleep/sleepy-condition.png", WikiChapter.Conditions, Text.SleepyWiki.WIKI_TEXT, Text.SleepyWiki.SHELL_FACTS,
            [
                new(Media("SleepyTopic", "sleepy-condition-screen.jpg"), "Sleepy on the status screen", Text.SleepyWiki.SLEEPY_SCREEN),
                new(Media("SleepyTopic", "sleepy-condition-overworld.jpg"), "Sleepy in the overworld", Text.SleepyWiki.SLEEPY_OVERWORLD)
            ],
            [new("Guide: Sleeping", Url.GUIDE_SLEEPING_CHAPTER), new("Guide: Sleepy", Url.GUIDE_SLEEPY_CHAPTER)]),

        new("butterfly-flower", "Butterfly / Flower", "Images/Icons/Emotions/ButterflyFlower/flower-condition.png", WikiChapter.Conditions, Text.FlowerWiki.WIKI_TEXT, Text.FlowerWiki.SHELL_FACTS,
            [
                new(Media("FlowerTopic", "flower-condition-screen.jpg"), "Flower on the status screen", Text.FlowerWiki.FLOWER_SCREEN),
                new(Media("FlowerTopic", "butterfly-condition-overworld.jpg"), "Butterfly in the overworld", Text.FlowerWiki.BUTTERFLY_OVERWORLD)
            ],
            [new("Guide: Butterfly / Flower", Url.GUIDE_BUTTERFLY_FLOWER_CHAPTER)]),

        new("injured", "Injured", "Images/Icons/Emotions/Injury/injury-condition.png", WikiChapter.Conditions, Text.InjuredWiki.WIKI_TEXT, Text.InjuredWiki.SHELL_FACTS,
            [
                new(Media("InjuredTopic", "injury-condition-screen.jpg"), "Injured on the status screen", Text.InjuredWiki.INJURED_SCREEN),
                new(Media("InjuredTopic", "injury-condition-overworld.jpg"), "Injured in the overworld", Text.InjuredWiki.INJURED_OVERWORLD)
            ],
            [new("Guide: Injured", Url.GUIDE_INJURED_CHAPTER)]),

        new("sick", "Sick", "Images/Icons/Emotions/Sick/sick-condition.png", WikiChapter.Conditions, Text.SickWiki.WIKI_TEXT, Text.SickWiki.SHELL_FACTS,
            [
                new(Media("SickTopic", "sick-condition-screen.jpg"), "Sick on the status screen", Text.SickWiki.SICK_SCREEN),
                new(Media("SickTopic", "sick-condition-overworld.jpg"), "Sick in the overworld", Text.SickWiki.SICK_OVERWORLD)
            ],
            [new("Guide: Sick", Url.GUIDE_SICK_CHAPTER)]),

        new("normal-attack", "Normal Attack", "Images/Icons/Combat/attack-icon2.png", WikiChapter.Combat, Text.NormalAttackWiki.WIKI_TEXT, Text.NormalAttackWiki.SHELL_FACTS,
            [new(Media("NormalAttackTopic", "normal-attack-formula.jpg"), "The normal attack formula", Text.NormalAttackWiki.FORMULA_IMAGE, IsWide: true)],
            [new("Guide: Normal Attack", Url.GUIDE_NORMAL_ATTACK_CHAPTER)]),

        new("finisher", "Finisher", "Images/Icons/Combat/finish-text.png", WikiChapter.Combat, Text.FinisherWiki.WIKI_TEXT, Text.FinisherWiki.SHELL_FACTS,
            [
                new(Media("FinisherTopic", "finish-ready.jpg"), "The finisher is ready", Text.FinisherWiki.FINISHER_PROGRESS_IMAGE),
                new(Media("FinisherTopic", "finish-charging.jpg"), "The finisher bar", Text.FinisherWiki.FINISHER_BAR_IMAGE)
            ],
            [new("Guide: Finisher", Url.GUIDE_FINISHER_CHAPTER)]),

        new("finisher-formula", "Finisher (formula)", "Images/Icons/Combat/finisher-bar.png", WikiChapter.Combat, Text.FinisherFormulaWiki.WIKI_TEXT, Text.FinisherFormulaWiki.SHELL_FACTS,
            [new(Media("FinisherFormulaTopic", "finisher-formula.png"), "The finisher formula", Text.FinisherFormulaWiki.FORMULA_IMAGE, IsWide: true)],
            [new("Guide: Finisher (formula)", Url.GUIDE_FINISHER_FORMULA_CHAPTER)]),

        new("specialty", "Specialty", "Images/Icons/Labels/special-label.png", WikiChapter.Combat, Text.SpecialtyFactorWiki.WIKI_TEXT, Text.SpecialtyFactorWiki.SHELL_FACTS,
            [new(Media("SpecialtyFactorTopic", "specialty-factor-table.jpg"), "The specialty chart", Text.SpecialtyFactorWiki.SPECIALTY_CHART_IMAGE, IsWide: true)],
            [new("Guide: Specialty", Url.GUIDE_SPECIALTY_FACTOR_CHAPTER)])
    ];

    private static string Media(string folder, string file) => $"Images/Wiki/{folder}/{file}";

    private static WikiImage HappinessBar(string name, string alt) =>
        new(Media("AreaPreferenceTopic", $"happiness-bar-{name}-1.jpg"), alt, Text.AreaPreferenceWiki.HAPPINESS_BAR, Media("AreaPreferenceTopic", $"happiness-bar-{name}-2.jpg"), true);
}