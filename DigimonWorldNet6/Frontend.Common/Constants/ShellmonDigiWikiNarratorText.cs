namespace DigimonWorld.Frontend.Common.Constants;

public static class ShellmonDigiWikiNarratorText
{
    public static class HomeScreen
    {
        public const string INTRO_TEXT = "Hey! Hello! I am Shellmon, the Digimon famous for being a know-it-all!\n" +
                                        "\n" +
                                        "This is the Digi-Wiki, a place where I get to share my knowledge with you.\n" +
                                        "\n" +
                                        "Click on any of the buttons to open the page of that topic.\n" +
                                        "\n" +
                                        "If you want even more information, after opening a topic, click any of the buttons in the \"More info\" to open the related online guide. If you want me to repeat the wiki text, just press the button in the top right corner of this text section.\n" +
                                        "\n" +
                                        "Or try your luck clicking on some of the items on the page, who knows when and what I'll tell you. \n" +
                                        "\n" +
                                        "Happy browsing!";
    }

    public static class NormalAttackWiki
    {
        public const string WIKI_TEXT = "The normal attack is your bread and butter in battle. Here is how the damage is calculated!\n" +
                                       "\n" +
                                       "Damage is based on the power of the attack, and on your offense minus the enemy's defense. The game applies some flooring along the way, so small differences may occur. The order of operations in the actual implementation may also differ slightly.\n" +
                                       "\n" +
                                       "The maximum damage, excluding RNG fluctuation, is reached once your offense exceeds the enemy's defense by 500 or more. Beyond that point, pumping more offense in won't help.\n" +
                                       "\n" +
                                       "The specialty factor is applied on top of this. More on that in the Specialty topic!";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "The specialty factor is calculated separately and multiplied on top of the raw damage. Even a tiny offense advantage can hit hard with the right matchup!\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Defense matters a lot at low offense values. Past the 500 gap threshold though, stacking more offense gives you nothing extra.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "The chance to hit a move is: moveAccuracy - (moveAccuracy * (victimSpeed - (attackerSpeed / 10)) / 1998). Speed matters in more ways than one!";

        public const string FORMULA_IMAGE = "This is the normal attack damage formula.\n" +
                                           "\n" +
                                           "The power of the attack forms the base. Offense minus defense makes it stronger or weaker, with some flooring applied. Once the offense exceeds the defense by 500, the maximum is reached: twice the power.";
    }

    public static class FinisherFormulaWiki
    {
        public const string WIKI_TEXT = "Once your finisher fires, how much damage it deals depends on how well you filled the bar!\n" +
                                       "\n" +
                                       "The finisher bar is a value between 0 and 80, displayed as 10 segments on screen. Each press of L1 or R1 during the finisher adds 2 to the bar.\n" +
                                       "\n" +
                                       "The bar only adds damage once it is more than half full. From there the damage goes up, and a full bar doubles it! With half a bar or less your finisher just does its normal damage.\n" +
                                       "\n" +
                                       "The specialty factor applies to finisher damage too, just like normal attacks!";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "The specialty factor applies to finisher damage the same way it does to normal attacks. A great matchup makes your finisher hit even harder!\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "The finisher bar starts empty every time. You need more than 20 presses before it adds any damage, and 40 to fill it up!\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "A finisher ignores the defense of the enemy. Only its own power, your offense, the specialty factor, the bar and a bit of luck count.";

        public const string FORMULA_IMAGE = "This is the finisher damage formula.\n" +
                                           "\n" +
                                           "The part with the bar (C) is never smaller than 1. It is 1 up to a value of 40, and goes up to 2 with a full bar of 80.";
    }

    public static class FinisherWiki
    {
        public const string WIKI_TEXT = "Every Digimon can perform a finisher by having a fitting move in slot 4. Once it is fully charged, press square to start it. Your Digimon then powers up for about 4 seconds and fires automatically!\n" +
                                       "\n" +
                                       "You can see the charge progress through the \"FINISH!!\" text displayed below the HP and MP bars during battle. It needs to reach a target value that depends on your Digimon's speed.\n" +
                                       "\n" +
                                       "There are 4 ways to charge it up:\n" +
                                       "- 1 per game tick (1/20th of a second) passively\n" +
                                       "- 4% of the target for every attack you successfully cast\n" +
                                       "- 6% of the target for every attack your Digimon blocks\n" +
                                       "- 8% of the target when one of your attacks gets blocked by the enemy\n" +
                                       "\n" +
                                       "The second and the last one add up! When your attack gets blocked, you gain 12% in total and the enemy who blocked it gains 6%.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "The finisher charge target is calculated as: 3000 - speed. Faster Digimon charge their finisher in fewer ticks!\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "An attack counts as successfully cast once your Digimon has finished its animation. It does not need to land, but it does not count when your Digimon gets hit before that.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Once you have started the finisher, it fires automatically after powering up. You can't stop it, but a hit from an enemy can!";

        public const string FINISHER_PROGRESS_IMAGE = "This shows the \"FINISH!!\" text visible during battle below the HP and MP display.\n" +
                                                    "\n" +
                                                    "The text grows as the charge fills up. Once it fully spells FINISH!!, press square to instruct your Digimon to do the finisher.\n" +
                                                    "\n" +
                                                    "Be careful not to get interrupted!";

        public const string FINISHER_BAR_IMAGE = "The finisher bar is displayed during your finisher attack.\n" +
                                               "\n" +
                                               "Mash L1 or R1 to fill it. Each press adds 2 to the internal value and the bar goes from 0 to 80.\n" +
                                               "\n" +
                                               "All 10 segments lit up means you hit 80.\n" +
                                               "\n" +
                                               "Get mashing!";
    }

    public static class SpecialtyFactorWiki
    {
        public const string WIKI_TEXT = "Every attack has a specialty and every Digimon has up to three specialties of its own. How they match up determines a factor that multiplies your damage!\n" +
                                       "\n" +
                                       "The game looks up the relation between the attack specialty and each of the defender's three specialties using a table. The three lookup values are summed up and then divided by 30 to create the final factor.\n" +
                                       "\n" +
                                       "This factor applies to both normal attacks and finishers. A good matchup can make a huge difference!\n" +
                                       "\n" +
                                       "Check the specialty chart to see which types score high against which defenders.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "None is for Digimon with fewer than three specialties. An empty place always counts as 10, which is exactly neutral.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Some specialty matchups are very one-sided. Fire attacking Earth scores a 20, while Earth attacking Fire only scores a 5. Type choices matter!\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "You can view which specialty a finisher uses in the finisher data spreadsheet linked in the guide.";

        public const string SPECIALTY_CHART_IMAGE = "This chart shows how each attacking specialty scores against defending specialties.\n" +
                                                  "\n" +
                                                  "The names on the left are the attacking type, the names at the top are the defending type.\n" +
                                                  "\n" +
                                                  "Higher values mean more damage. Look up the attacker's type against each of the defender's 3 specialties, sum the three values, then divide by 30 to get the final factor.";
    }

    public static class PraisingWiki
    {
        public const string WIKI_TEXT = "If your Digimon is feeling a bit blue, or you just want it to be even happier. Then praise it!\n" +
                                       "\n" +
                                       "By praising your Digimon you'll increase its happiness according to the following formula:\n" +
                                       "- floor(discipline * 0.1) + 2\n" +
                                       "\n" +
                                       "So the higher your discipline the more happiness is gained.\n" +
                                       "\n" +
                                       "However, the discipline is reduced since you're such a gentle tamer. Meaning you get a reduced effect after each praise.\n" +
                                       "\n" +
                                       "Each praise will lower discipline by 5.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Happiness is a bonus criterion for certain evolutions. Praising can help you reach high threshold values.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Happy Digimon do not lose as much lifespan compared to unhappy Digimon. Check the lifespan topic for more information on this.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Alternating praising and scolding will reduce both happiness and discipline.";

        public const string PRAISING_MENU_ACTION = "Open the menu by pressing triangle and you'll find the Praise command.\n" +
                                                 "\n" +
                                                 "Issue it to pet your Digimon and raise its happiness.";
    }

    public static class ScoldingWiki
    {
        public const string WIKI_TEXT = "Are you looking to increase the discipline of your Digimon? Or do you want to get it to eat some of those devilish chips? Look no further!\n" +
                                       "\n" +
                                       "You can punish your Digimon when it refuses to eat a Port.potty or even those horrible DV Chips.\n" +
                                       "\n" +
                                       "Scold it after it refused to eat an item you tried to feed it or pooped on the ground. This is considered a reasonable scold and it will increase discipline.\n" +
                                       "\n" +
                                       "This in turn increases discipline by 8. If you are playing the US version it will also increase happiness by 3! Good for you!\n" +
                                       "\n" +
                                       "Scolding in other situations will always increase discipline by 2 and decrease happiness by 10.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Discipline is a bonus criterion for certain evolutions. Scolding can help you reach high threshold values.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Highly disciplined Digimon will give you more time to find a toilet once the need to poop arises.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Alternating scolding and praising will reduce both discipline and happiness.";

        public const string SCOLDING_MENU_ACTION = "Open the menu by pressing triangle and you'll find the Scold command.\n" +
                                                 "\n" +
                                                 "Issue it to tell your Digimon who's the boss around here.\n" +
                                                 "\n";
    }

    public static class FoodWiki
    {
        public const string WIKI_TEXT = "Food gives your Digimon a set amount of energy and an increase or decrease in weight.  Some foods also reduce Tiredness, increase Happiness and/or Discipline as well as certain stats.\n" +
                                       "\n" +
                                       "Over time and when performing actions energy will go down.  A Digimon becomes hungry at fixed times, independent of its energy level.  When your Digimon gets hungry the starvation timer starts.\n" +
                                       "Either feed it until the energy storage hits a certain threshold or wait for the timer to run out to stop its hunger.\n" +
                                       "\n" +
                                       "If the starvation timer runs out while the energy value is below threshold then it'll result in a care mistake.\n";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Each Digimon has a favorite food which gives them 40% more energy and +2 Happiness!\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "When your Digimon's energy level reaches 0 it loses 1 weight every 10 minutes in-game.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Every training costs 1 or 2 extra energy, depending on where you train.";

        public const string MUSHROOM_OVERWORLD = "Mushrooms are one of the common food items you can find in the overworld.\n" +
                                                "\n" +
                                                "Keep your eyes peeled for other items too!\n" +
                                                "\n" +
                                                "Who knows what you might find.";

        public const string MEAT_FARM_OVERWORLD = "Every day you'll be able to get some meat from the meat farm. Yes, we grow meat on a farm.\n" +
                                                "\n" +
                                                "For free even!\n" +
                                                "\n" +
                                                "It's great stuff! Do give it a go, will you? *smiles*";
    }

    public static class WeightWiki
    {
        public const string WIKI_TEXT = "The weight of your Digimon is a very dynamic parameter as it is influenced by many events.\n" +
                                       "\n" +
                                       "The following events influence the weight of your Digimon:\n" +
                                       "\n" +
                                       "- Feeding: Depending on the food it either reduces or increases weight.\n" +
                                       "- Sleeping: Reduction of 1/10th of the default weight.\n" +
                                       "- Pooping: Reduction of 1/4th of the poop size plus a random value between 0 and 3.\n" +
                                       "- 0 Energy: Reduction of 1 every 10 minutes while your Digimon has 0 energy.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Default weight can be found in the datasheet \"Digimon Raise\".\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Time passed through training will not induce the weight reduction from 0 energy.";

        public const string WEIGHT_SCREEN = "You can view the weight of your Digimon in the PROFILE section of the Status tab of the Digimon menu.\n" +
                                           "\n" +
                                           "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, at the top you'll find the PROFILE section.";

        public const string BIG_BERRY = "This is called the Big Berry.\n" +
                                       "\n" +
                                       "This chunker of a berry fills your Digimon right up and makes it put on a whopping 10 weight!\n" +
                                       "\n" +
                                       "You'll hardly recognize it after feeding one.";

        public const string PRICKLY_PEAR = "Ouch! That's a spiky one. It's the Pricklypear.\n" +
                                          "\n" +
                                          "It's hard to digest and as a result your Digimon will lose 5 weight!\n" +
                                          "\n" +
                                          "It does get you nice and toned though.";

        public const string STEAK = "Ohhh that's bloody. . . Perhaps Myotismon's favorite, a Steak.\n" +
                                    "\n" +
                                    "This risky piece of meat fills you up but won't increase your weight.\n" +
                                    "\n" +
                                    "Might make you sick though!";

        public const string CHAIN_MELON = "Aaahh so ripe. . . I like ripe melons. . . This beauty is a Chain Melon.\n" +
                                         "\n" +
                                         "This wondrous fruit does many things. Among them is increasing weight by 3.\n" +
                                         "\n" +
                                         "It'll also make you much less tired, much happier and increase lifespan. Some bad ones make you sick though.";

        public const string MOLDY_MEAT = "Pwaaaah. . . what's that smell. . . Oh I see, Moldy Meat.\n" +
                                        "\n" +
                                        "This yucky piece of \"meat\" increases weight by 2 but it's a surefire way to get sick.\n" +
                                        "\n" +
                                        "Hard to believe anyone likes it, let alone loves it. But yet some do. . . ";

        public const string DIGICATFISH = "Great catch! The Digicatfish, very filling and a solid way to increase weight.\n" +
                                          "\n" +
                                          "This hefty fish will increase your weight by 5.\n" +
                                          "\n" +
                                          "You can also use them to easily catch Digiseabass, they also love them!";

        public const string DIGISEABASS = "This is a rather peculiar fish, the Digiseabass.\n" +
                                          "\n" +
                                          "Consuming this big boy will result in a weight gain of 4 while also increasing your lifespan by a little.\n" +
                                          "\n" +
                                          "Invigorating!";

        public const string BLACK_TROUT = "Ah, the Black Trout. This is an odd one out.\n" +
                                         "\n" +
                                         "Its remarkable nutritional value will increase your stats but. . . lower your weight by 2!\n" +
                                         "\n" +
                                         "It remains a mystery to me still. . . ";

        public const string GOLD_ACORN = "So shiny. . . It's very precious, this little Golden Acorn.\n" +
                                        "\n" +
                                        "Feed it or sell it. It's up to you. Feeding it will increase weight by 4.\n" +
                                        "\n" +
                                        "Selling it though. . . gets you 4000 bits.";
    }

    public static class PoopWiki
    {
        public const string WIKI_TEXT = "Digimon poop on a somewhat regular basis. Be sure to find a potty in time or things get stinky.\n" +
                                       "\n" +
                                       "The interval of the need to poop is based on the stage:\n" +
                                       "- Baby: 3h\n" +
                                       "- Rookie: 4h\n" +
                                       "- Champion: 6h\n" +
                                       "- Ultimate: 6h\n" +
                                       "\n" +
                                       "Once the need to potty arises you'll have 12 seconds plus 0.6 seconds per discipline to find a potty.\n" +
                                       "So the minimum is 12 seconds and the maximum is 72 seconds.\n" +
                                       "\n" +
                                       "Fail to find a potty and your Digimon will poop in the overworld. This will decrease happiness by 10 and discipline by 5, increase care mistakes and virus bar by 1.\n";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "The virus bar has a total value of 16.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "Fill up the virus bar and your Digimon will evolve into Sukamon.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "In the US version of the game the time between poops is doubled when your Digimon poops in a toilet or the world.\n" +
                                         "\n" +
                                         "Shell Fact Four\n" +
                                         "If the size of a poop goes above a certain value the game renders it upside down. Use the cheat sheet for Cheat Engine to change the size of poops on the screen.";

        public const string TOILET_FILE_CITY = "File City has a toilet where you can take your Digimon to when it needs to poop.\n" +
                                             "\n" +
                                             "There's a bunch of other places that have toilets too so keep an eye out for them so you know where to go when the time comes.\n" +
                                             "\n" +
                                             "If you visit a new place you might wanna buy some Port.pottys just in case.";

        public const string PORTPOTTY_SHOP = "You can buy Port.pottys in the shop in File City. They sure come in handy when you go out exploring and need a toilet in a pinch.\n" +
                                            "\n" +
                                            "My advice. . . Always have a couple on you just in case. *smiles*";
    }

    public static class AgeWiki
    {
        public const string WIKI_TEXT =
            "Every Digimon starts out with 360 hours of lifespan. During its lifetime it will reduce naturally each hour but it may also be increased or decreased by certain events. When lifespan decreases to 0 it passes away and becomes an egg.\n" +
            "\n" +
            "The following events increase lifespan:\n" +
            "- Ultimate evolution (non-item): 96h\n" +
            "- Eating a Chain Melon: 20h\n" +
            "- Eating a Digiseabass: 3h\n" +
            "\n" +
            "The following events reduce lifespan:\n" +
            "- Each passing hour: 1h\n" +
            "- Every 4th hour: 0-4h, based on happiness\n" +
            "- Feeding a DV Chip: 24h";

        public const string SHELL_FACTS = "Whether you're a brother or whether you're a mother\n" +
                                         "You're stayin' alive. . .  stayin' alive. . . \n" +
                                         "Feel the city breakin' and everybody shakin'\n" +
                                         "And we're stayin' alive. . .  stayin' alive. . . \n" +
                                         "Ah. . . ha. . .  ha. . .  ha. . .  stayin' alive. . .  stayin' alive. . . \n" +
                                         "Ah. . .  ha. . .  ha. . .  ha. . .  stayin' alive";

        public const string AGE_SCREEN = "You can view the age of your Digimon in the PROFILE section of the Status tab of the Digimon menu.\n" +
                                        "\n" +
                                        "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, at the top you'll find the PROFILE section.\n" +
                                        "\n" +
                                        "This number goes up each time a day passes. So your Digimon might be less than 24h old but still have an age of 1.\n" +
                                        "\n" +
                                        "The remaining lifespan of your Digimon is not visible in game. It is to remain a mystery as Jijimon would say.";

        public const string HAPPINESS_THRESHOLDS = "This image shows the happiness thresholds for the lifespan reduction.\n" +
                                                  "\n" +
                                                  "From top to bottom the ranges are:\n" +
                                                  "- 97 to 100\n" +
                                                  "- 80 to 83\n" +
                                                  "- 28 to 31\n" +
                                                  "-  -20 to -17\n" +
                                                  "-  -72 to -69\n" +
                                                  "-  -100 to -97\n" +
                                                  "\n" +
                                                  "Perhaps you already noticed but. . . the visual of the happiness bar sometimes overlaps two ranges. So you can't reliably use it.";
    }

    public static class TirednessWiki
    {
        public const string WIKI_TEXT = "Digimon, though being digital, get tired from activities. Once they get too tired, they get the tired condition.\n" +
                                       "\n" +
                                       "The tiredness value can be anywhere between 0 and 100. From 80 and up your Digimon will get the tired condition.\n" +
                                       "While tired the following applies to your Digimon:\n" +
                                       "- Lose 2 happiness every 5 minutes\n" +
                                       "- Only gain 1 point per stat when training at 100 tiredness\n" +
                                       "- Higher chance of injury after battle\n" +
                                       "- Get sleepy faster\n" +
                                       "- May get hungry faster\n" +
                                       "- Increased chance of getting sick when staying up too long\n";


        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "A Happymushrm reduces tiredness, quite the funny mushroom I suppose.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "If your Digimon likes the area it's in it will reduce tiredness, both awake and asleep.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "A spiny green reduces as much tiredness as a Chain Melon. Such powerful foods!\n" +
                                         "\n" +
                                         "Shell Fact Four\n" +
                                         "Resting at Punimon's reduces tiredness by 10. When Centarumon heals an injury or sickness in the clinic, tiredness is even reduced to 50 if it is higher!";

        public const string DRIMOGEMON_CARRY_DIRT_QUEST = "Drimogemon has you carrying dirt? Good for you! You'll get a nice workout, but keep in mind that this tires out your Digimon rather quickly.\n" +
                                                       "\n" +
                                                       "Each load you haul will increase tiredness by 10!\n" +
                                                       "\n" +
                                                       "Don't let that stop you though, just rest and eat in time and you'll be alright. *smiles reassuringly*";

        public const string TRAINING_GYM = "Training makes your Digimon stronger and allows it to evolve into other great Digimon.\n" +
                                          "\n" +
                                          "This makes it an essential aspect of being a good tamer.\n" +
                                          "\n" +
                                          "However it makes your Digimon tired as well. You, being the great tamer you are, keep an eye out for its tiredness and know that training increases tiredness between 6 and 10 per hour of training.\n" +
                                          "\n" +
                                          "Keep your Digimon well fed and you'll have to rest less.\n" +
                                          "\n" +
                                          "Every training costs a bit of happiness. When it leaves your Digimon at 70 tiredness or more, it costs 3 extra happiness and 3 discipline.\n" +
                                          "\n" +
                                          "Don't overwork your friend!";
    }

    public static class SleepWiki
    {
        public const string WIKI_TEXT = "Each and every Digimon requires a good sleep from time to time. When a Digimon is still awake at the time it should wake up, it counts as a care mistake.\n" +
                                       "\n" +
                                       "Fresh Digimon sleep 1 hour after being awake for 3 hours. In-Training Digimon sleep 3 hours after being awake for 7 hours.\n" +
                                       "\n" +
                                       "Digimon of the Rookie stage and up sleep in specific time slots, based on their schedule.\n" +
                                       "- Sunup: 16:00 - 1:00\n" +
                                       "- Day: 19:00 - 4:00\n" +
                                       "- Groggy: 22:00 - 7:00\n" +
                                       "- Sleepy: 2:00 - 11:00\n" +
                                       "- Sunset: 7:00 - 16:00\n" +
                                       "- Night: 10:00 - 19:00\n";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Your Digimon will get sleepy earlier based on tiredness. At 60 tiredness and up the effect is the strongest and your Digimon will get sleepy 10 minutes earlier every 10 minutes.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "The better your Digimon sleeps, the more HP/MP will be restored and the more tiredness is reduced.";

        public const string SLEEPING_SCHEDULE = "Depending on the sleeping schedule of your Digimon it'll want to sleep during specific hours. You can find its sleeping schedule in the PROFILE section of the Digimon menu.\n" +
                                               "\n" +
                                               "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the top section you'll find the PROFILE section and under ACTIVE you'll see the sleeping schedule.\n" +
                                               "\n" +
                                               "As you can see this sleeping schedule is the day schedule which means this Digimon wants to sleep from 19:00 till 4:00.";
    }

    public static class AreaPreferenceWiki
    {
        public const string WIKI_TEXT = "Your Digimon might like or dislike a zone, or feel indifferent about it. The latter is true for most zones.\n" +
                                       "\n" +
                                       "When a Digimon likes or dislikes a zone you can tell by the animation of the face on the happiness bar.\n" +
                                       "\n" +
                                       "While in a zone your Digimon likes the following effects are active:\n" +
                                       "- Happiness is increased by 1 every 60 minutes\n" +
                                       "- Tiredness is decreased by 2 every 60 minutes\n" +
                                       "- Sleep regenerates 20% more HP and MP and tiredness is reduced by 20% more\n" +
                                       "\n" +
                                       "While in a zone your Digimon dislikes the following effects are active:\n" +
                                       "- Happiness is decreased by 1 every 60 minutes\n" +
                                       "- Tiredness is increased by 1 every 60 minutes\n" +
                                       "- Sleeping regenerates 20% less HP and MP and tiredness is reduced by 20% less ";

        public const string SHELL_FACTS = "";
        
        public const string HAPPINESS_BAR = "This shows the happiness bars and their animation when your Digimon likes or dislikes a zone.\n" +
                                           "\n" +
                                           "From top to bottom:\n" +
                                           "- Disliked area, happiness range 0 to 100\n" +
                                           "- Disliked area, happiness range -1 to -100\n" +
                                           "- Liked area, happiness range 0 to 100\n" +
                                           "- Liked area, happiness range -1 to -100";
    }

    public static class HungryWiki
    {
        public const string WIKI_TEXT = "After a while your Digimon will get hungry. Feed it food to increase its energy level and once high enough it won't be hungry anymore.\n" +
                                       "\n" +
                                       "If you don't feed it in time and the starvation timer runs out then the hunger will go away and the care mistake count goes up by one.\n" +
                                       "\n" +
                                       "Please feed your Digimon!";

        public const string SHELL_FACTS = "";
        
        public const string HUNGER_SCREEN = "When hungry, your Digimon will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                           "\n" +
                                           "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.";

        public const string HUNGER_OVERWORLD = "When hungry, your Digimon will have an emotion bubble with a meat icon above its head. As long as this emotion bubble is visible it is hungry.\n" +
                                              "\n" +
                                              "It will make uncomfortable movements and growl.\n" +
                                              "\n" +
                                              "Doesn't it make you want to feed it?";
    }

    public static class PoopyWiki
    {
        public const string WIKI_TEXT = "Ah it's time to find a toilet again!\n" +
                                       "\n" +
                                       "On a regular basis your Digimon will feel the need to use the toilet.\n" +
                                       "\n" +
                                       "Take it to a toilet in the overworld or File City, or feed it a Port.potty to end this status effect.\n" +
                                       "\n" +
                                       "Fail to do so and your Digimon will poop where it is standing which will also end the status effect.\n" +
                                       "\n" +
                                       "The higher the discipline the longer your Digimon will hold it in. But it can only hold for so long!";

        public const string SHELL_FACTS = "";

        public const string POOPING_SCREEN = "When your Digimon has to poop it will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                            "\n" +
                                            "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.\n" +
                                            "\n" +
                                            "On this screen you'll also find the virus bar labeled as Vir.";

        public const string POOPING_OVERWORLD = "When your Digimon has to poop it will have an emotion bubble with a turd icon above its head.\n" +
                                               "\n" +
                                               "It will stomp its feet and possibly even grab its butt.\n" +
                                               "\n" +
                                               "Please get it to a toilet, will you?";
    }

    public static class TiredWiki
    {
        public const string WIKI_TEXT = "You might not expect this but your Digimon can get tired after consuming too much energy. Once the tiredness level reaches a critical value of 80 or higher it'll become tired.\n" +
                                       "\n" +
                                       "When this happens you'll see the tired emotion appear above its head.\n" +
                                       "\n" +
                                       "Give it some food or let it rest to cure its tired condition.\n" +
                                       "\n" +
                                       "Let's not overwork our dearest friend, shall we?";


        public const string SHELL_FACTS = "";

        public const string TIRED_SCREEN = "When your Digimon is tired it will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                              "\n" +
                                              "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.\n";

        public const string TIRED_OVERWORLD = "You'll notice a change in your Digimon's behavior once it gets tired. An emotion bubble with a falling droplet will appear and its posture is slumped forward.\n" +
                                                 "\n" +
                                                 "It's time to let it rest or feed it to reduce its tiredness.";
    }

    public static class SleepyWiki
    {
        public const string WIKI_TEXT = "Each and every Digimon requires a good sleep from time to time. When a Digimon is still awake at the time it should wake up, it counts as a care mistake.\n" +
                                       "\n" +
                                       "Fresh Digimon sleep 1 hour after being awake for 3 hours. In-Training Digimon sleep 3 hours after being awake for 7 hours.\n" +
                                       "\n" +
                                       "Digimon of the Rookie stage and up sleep in specific time slots, based on their schedule.\n" +
                                       "- Sunup: 16:00 - 1:00\n" +
                                       "- Day: 19:00 - 4:00\n" +
                                       "- Groggy: 22:00 - 7:00\n" +
                                       "- Sleepy: 2:00 - 11:00\n" +
                                       "- Sunset: 7:00 - 16:00\n" +
                                       "- Night: 10:00 - 19:00\n";

        public const string SHELL_FACTS = "";

        public const string SLEEPY_SCREEN = "When your Digimon is sleepy it will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                          "\n" +
                                          "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.";
        
        public const string SLEEPY_OVERWORLD = "Once sleepy your Digimon will appear drowsy and have a sleep icon in an emotion bubble above its head.\n" +
                                             "\n" +
                                             "Tell it good night and let it rest. Once it wakes up it'll be ready for another day!";
    }
    
    public static class FlowerWiki
    {
        public const string WIKI_TEXT = "This is a nasty condition, be sure to get rid of it quickly. Your Digimon is feeling miserable and is losing stats quickly! It will start feeling better if you let it be though.\n" +
                                       "\n" +
                                       "When happiness is negative and your Digimon has no other condition then the butterfly/flower condition may occur at any given moment. This is dependent on RNG and the chance to occur increases as happiness gets lower.\n" +
                                       "Every 10 minutes the game rolls RNG and if the check passes this condition will be applied.\n" +
                                       "\n" +
                                       "The calculation is: happiness invert - discipline > RNG value between 0 and 100." +
                                       "\n" +
                                       "During this condition the following effects take place:\n" +
                                       "- Every 0.75 minutes happiness is increased by 1\n" +
                                       "- Every 15 minutes stats are reduced by 2%";
        
        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "This condition is exclusive and will disappear when any other condition becomes active.";

        public const string FLOWER_SCREEN = "When your Digimon has the butterfly / flower condition it will have a status modifier (flower) in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                           "\n" +
                                           "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.\n";

        public const string BUTTERFLY_OVERWORLD = "A Digimon afflicted by the butterfly / flower condition will gawk at the sky aimlessly and have a butterfly flying around its head.\n" +
                                                 "\n" +
                                                 "Cheer it up until its happiness is positive and the condition will go away! Quick!\n" +
                                                 "\n" +
                                                 "Or wait until its happiness is raised to 0 by the condition, but it will lose stats in return. Yikes!";
    }

    public static class InjuredWiki
    {
        public const string WIKI_TEXT = "Battles are an integral part of the game but they injure your Digimon. Once your Digimon gets injured get it cured or it might fall ill after time!" +
                                       "\n" +
                                       "Cure it by taking it to the clinic of Centarumon or feeding it a bandage or medicine.\n" +
                                       "\n" +
                                       "The chance of your Digimon getting injured after battle is as follows:\n" +
                                       "- Chance for injury = Tiredness - the percentage of HP that is left";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Bandages and medicine can be bought from the store. Bandages can also be obtained as a drop from Psychemon. Medicine is dropped by PlatinumSukamon. Both have only a 10% chance of dropping though.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "The clinic costs 300 bits. If you have less, Centarumon only takes what you have.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Numemon and Sukamon can heal by eating poop, the bigger the poop the higher the chance of healing!\n" +
                                         "\n" +
                                         "Shell Fact Four\n" +
                                         "With full HP at the end of a battle, your Digimon never gets injured. Keep it healthy and rested to stay safe!";

        public const string INJURED_SCREEN = "When your Digimon has the injured condition it will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                            "\n" +
                                            "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.\n";

        public const string INJURED_OVERWORLD = "A Digimon suffering from an injury will hunch forward and have a bandage in an emotion bubble by its head.\n" +
                                               "\n" +
                                               "If not treated this will result in sickness eventually.";
    }

    public static class SickWiki
    {
        public const string WIKI_TEXT = "Oh deary me, has your Digimon fallen ill? This is not good, sickness should be cured quickly before your Digimon loses a life!\n" +
                                       "\n" +
                                       "Did it perhaps eat Moldy Meat or leave it injured for too long? How about staying in a screen of a disliked zone? All these can cause sickness.\n" +
                                       "\n" +
                                       "Please cure its sickness by feeding it medicine or taking it to the clinic of Centarumon.\n" +
                                       "\n" +
                                       "If you happen to have a Sukamon or Numemon you might try your luck by letting it eat poop. The bigger the poop the higher the chance of curing the illness.";

        public const string SHELL_FACTS = "Shell Fact One\n" +
                                         "Medicine is available in the store, or obtained as a drop from PlatinumSukamon at a drop rate of 10%.\n" +
                                         "\n" +
                                         "Shell Fact Two\n" +
                                         "The clinic of Centarumon costs 300 bits, but you can still get cured if you're out of bits. Then you only pay what you have.\n" +
                                         "\n" +
                                         "Shell Fact Three\n" +
                                         "Rather niche and. . . peculiar. . . but if you have a Numemon or Sukamon then they can heal by eating poop, the bigger the poop the higher the chance of healing!";

        public const string SICK_SCREEN = "When your Digimon has the sick condition it will have a status modifier in the CONDITION section of the Status tab of the Digimon menu.\n" +
                                            "\n" +
                                            "To get to this screen, open the main menu by pressing triangle. Then open the Digimon menu. It opens up at the Status tab, in the bottom left corner you'll find the CONDITION section.\n";

        public const string SICK_OVERWORLD = "A Digimon suffering from sickness will hunch forward and have a syringe in an emotion bubble by its head.\n" +
                                               "\n" +
                                               "If not treated this will result in the loss of a life eventually so be sure to cure it in time!";
    }
}