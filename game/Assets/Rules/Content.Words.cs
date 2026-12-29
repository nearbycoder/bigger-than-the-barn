using System.Collections.Generic;

namespace Bttb.Rules
{
    /// <summary>A row on the shelf for the good ones: full once you have ever brought home one of each.</summary>
    public sealed class ShelfDef { public string Id, Name, Line; public string[] Items; }
    /// <summary>Something forgotten in the hoard. K: how good it is (1 = usual). Model: what to show for it.</summary>
    public sealed class FindDef { public string Id, Name, Line, Model; public double K; }

    // Every sentence the rules own: what is said the first time a thing is taken, the shelves, and what turns up when you dig.
    public static partial class Content
    {
        public static readonly List<ShelfDef> Shelves = new(); public static readonly List<FindDef> Finds = new();
        static void L(string id, string line) { if (item.TryGetValue(id, out var k)) k.Line = line; }
        static void S(string id, string name, string line, params string[] items) => Shelves.Add(new ShelfDef { Id = id, Name = name, Line = line, Items = items });
        static void F(string id, string name, string model, double k, string line) => Finds.Add(new FindDef { Id = id, Name = name, Model = model, K = k, Line = line });

        static void Words()
        {
            // Act 1
            L("spoon", "There is a tiny barn on the handle. You decide to get one of those.");
            L("teacup", "Still warm. Somebody was going to drink that.");
            L("teapot", "It came with half a pot of tea and no apology.");
            L("pan", "You can see your face in it. Your face is delighted.");
            L("candle", "For seeing in the dark, which you can do anyway.");
            L("key", "It opens something. Finding out what is somebody else's evening.");
            L("watch", "Eleven minutes slow. This explains the farmer.");
            L("spectacles", "Somewhere nearby, a man is saying good morning to a coat.");
            L("eggcup", "Four minutes exactly. Whoever that was for has standards.");
            L("thimble", "A bucket, if you are very thirsty and very small.");
            L("apple", "The best one in the bowl. The others know.");
            L("pie", "Left on the sill to cool. It does not say who for.");
            L("cheese", "It put up more of a fight than the cat.");
            L("yarn", "It was going to be a cardigan. The cat would like a word.");
            L("sock", "The other one is still on the line, telling everybody.");
            L("teddy", "One ear has been chewed. You know professional work when you see it.");
            L("boot", "Just the left one. You are not a monster.");
            L("book", "Three weeks overdue. Let them try and fine you.");
            L("jam", "Gooseberry, second prize. There was some feeling about that.");
            L("bread", "Warm bread is the hardest thing in the world to fly straight with.");
            L("cushion", "You have slept on stones all your life. Nobody mentioned cushions.");
            L("hat", "Worn once a week, to be looked at by people in other hats.");
            L("mushroom", "Safe to eat, as far as you know. You know very little about mushrooms.");
            L("basket", "They had only gone to look at a heron.");
            L("chest", "Kept behind the barn, by a man who always said he had no treasure. Now he is telling the truth.");
            // Act 2
            L("lantern", "It was left on so that nobody would trip. They will manage.");
            L("goblet", "It says Arthur on it. You are Arthur now, on paper.");
            L("cake", "It says Happy Birthday, and then a name, which you ate.");
            L("pumpkin", "First prize three years running. It was not running fast enough.");
            L("churn", "Forty pints. You had spilled eleven by the gate.");
            L("hen", "She has views on the flying and shares all of them.");
            L("barrow", "It squeaks going up as well. Nobody could have known.");
            L("scarecrow", "Eleven years in that field, and you are the first to ask him anywhere.");
            L("skep", "The honey is yours. So are the bees.");
            L("barrel", "It sloshes. The farmer has asked after it twice, and after the hen once.");
            L("hay", "A breakfast, a bed and a sneeze.");
            L("sheep", "She went quite limp. It turns out she has always wanted to see the roof.");
            L("pig", "The pig is calm. The pig had been telling them about you for weeks.");
            L("laundry", "Three shirts, two sheets, and the full attention of the lane.");
            L("weathervane", "The wind still comes from the west. There is just nobody up there to say so.");
            L("cow", "She chewed the whole way. You have never been so thoroughly ignored.");
            L("cart", "The horse had been unhooked for lunch. The horse tells this story better.");
            L("sack", "There is a thin white line across the valley now. It ends at your door.");
            L("crate", "It says THIS WAY UP. You did your best.");
            L("birdbath", "The sparrows stayed in. They say the view is better, but there is a draught.");
            L("bench", "It has a small plaque: for Edith, who loved this view. You have shown her some others.");
            L("woodpile", "Six weekends of stacking. You took it from the bottom, to see.");
            L("trough", "The pigs looked at where it had been, and then at you, and then at the time.");
            L("plough", "It has gone in a straight line all its life. It did not care for the corners.");
            L("outhouse", "It was occupied. He has finished his newspaper and would like to be put back.");
            L("signpost", "It still points to the next village. Twice a flight it is even right.");
            L("gate", "You shut it behind you, out of manners. It did not help.");
            // Act 3
            L("stall", "Two leeks fell off over the bridge, and were sold before they landed.");
            L("rowboat", "There was a man in it. He swam off quite politely.");
            L("statue", "The Mayor is telling people it was a robbery, and not a review.");
            L("bell", "It rings when you turn left. You will be turning left a good deal.");
            L("signboot", "The sign was a boot. The shop sold boots. You feel you have understood shopping.");
            L("carriage", "The Mayor's spare shoes were inside. You left them in the road, in step.");
            L("well", "It came with all the wishes. Most of them are about the weather.");
            L("haystack", "There is a needle in it. You found it at once, with your foot.");
            L("appletree", "About eighty apples, and no need to choose.");
            L("bandstand", "The trombonist stayed on as far as the river.");
            L("maypole", "They danced round it for two hundred years and not one of them thought to pull.");
            L("fountain", "It carried on for a while afterwards, out of habit.");
            L("cottage", "The kettle was on. You flew level the whole way, and it boiled at the door.");
            L("dovecote", "The doves have decided that it was the valley that moved.");
            L("lamppost", "The lamplighter came round at dusk, and stood there for a while with his pole.");
            L("shed", "There was a husband in it. He had been hoping for something like this.");
            L("tent", "There were boots sticking out at one end. You turned round and handed him down.");
            L("banner", "It says BEWARE OF THE DRAGON. You have hung it by the door.");
            L("granary", "A whole winter of barley, and one mouse who thinks this is what happens if you are good.");
            L("forge", "He finished the horseshoe on the way. You have no horse. You kept the horseshoe.");
            L("townhouse_b", "The family waved from every window in turn, smallest at the top.");
            // Act 4
            L("townhouse_a", "Three floors and no lift, until now.");
            L("townhouse_c", "It had leaned on the house next door for ninety years. Next door is standing up straighter.");
            L("mill", "The wheel is still going round. It thinks you are a river.");
            L("barge", "Nine tons of Cheddar, and four days late as it was.");
            L("barn", "You could not see over its doorstep once. It comes up like a mushroom.");
            L("windmill", "It makes its own wind now, which feels like cheating.");
            L("watchtower", "The man on watch saw you coming, and wrote it down very neatly.");
            L("trebuchet", "They had been building it for you since March. It seemed rude not to.");
            L("wall", "The castle has a draught now, and a view.");
            L("church", "You waited until the end of the sermon. So had everybody.");
            L("gatehouse", "It was locked, so you took the lock, the gate and the man with the key. You put the man back.");
            L("tower", "There was a princess in it. She asked if you could go round once more.");
            L("bridge", "The troll has asked where to send his post.");
            L("keep", "It is called the keep, so you will.");
            L("inn", "It is called the Dragon's Head. You had a word with the sign.");
            L("townhall", "They were in a meeting about you. The vote went ahead, and you lost by nine.");
            // Act 5
            L("abbey", "The monks did not look up. Being carried off is on the rota for Thursdays.");
            L("crag", "Three men have climbed it. You have made it much easier for the fourth.");
            L("grove", "Two hundred trees and one owl, and the owl is furious.");
            L("fieldroll", "It rolled up on the second try. There are four sheep in the middle, quite warm.");
            L("viaduct", "Nineteen arches, forty years. You are holding it by the middle, like a comb.");
            L("cloud", "It is wet all the way through. Nobody had mentioned that.");
            L("hill", "It had been lying down for ten thousand years, and gets up like a grandfather.");
            L("snowcap", "You have always wanted to know what the top tastes like. It tastes like the bottom, but later.");
            L("lakemoon", "It came off the water in one piece. The other one is still up there, saying nothing.");
            L("stonering", "Nobody has ever known what it was for. It was for this.");

            S("tea", "Tea for one", "All it wants is a guest.", "teacup", "teapot", "spoon", "jam", "bread");
            S("bedside", "The bedside table", "Everything a person looks for in the dark.", "candle", "book", "watch", "spectacles", "teddy");
            S("lost", "Lost property", "Everybody in the valley is missing one of these.", "key", "sock", "boot", "hat", "thimble");
            S("supper", "A plain supper", "Not one of these was plain by the time you got it home.", "eggcup", "cheese", "pie", "apple", "pan");
            S("birthday", "Somebody's birthday", "Many happy returns. There will be no returns.", "cake", "goblet", "lantern", "cushion", "yarn");
            S("chores", "The farmer's Monday", "He has had to take the day off.", "barrow", "churn", "barrel", "hay", "cart");
            S("noisy", "The noisy shelf", "It is never quite quiet, and one of them is laying.", "hen", "sheep", "pig", "cow");
            S("harvest", "Harvest home", "He looks happier up here.", "pumpkin", "skep", "scarecrow", "haystack", "laundry");
            S("square", "Market day", "Tuesdays are very quiet now.", "stall", "statue", "fountain", "signboot", "well");
            S("fair", "The summer fair", "It runs all year, and only you go.", "bandstand", "maypole", "carriage", "rowboat", "dovecote");
            S("skyline", "The old skyline", "Everything that used to be taller than you.", "weathervane", "barn", "windmill", "mill", "appletree");
            S("street", "A nice quiet street", "Good neighbours. No through traffic.", "cottage", "townhouse_a", "townhouse_c", "bridge", "barge");
            S("picnic", "Lunch outdoors", "It has not rained in here once.", "basket", "mushroom", "bench", "birdbath");
            S("yard", "Round the back", "Nobody had tidied it since the old king. You have.", "crate", "sack", "woodpile", "trough", "plough");
            S("way", "The way to anywhere", "There were a great many people on the road today, all asking.", "signpost", "gate", "lamppost");
            S("garden", "The bottom of the garden", "He always meant to clear it out.", "outhouse", "shed", "granary", "chest");
            S("camp", "Under canvas", "It sleeps forty. With you outside, none of them did.", "tent", "banner", "forge");
            S("council", "The town council", "They are still in session. They have reached any other business.", "townhall", "inn", "townhouse_b");
            S("bells", "Things with bells on", "On the hour they all go off together, more or less.", "bell", "church", "abbey");
            S("siege", "One castle, some assembly", "It took them eighty years. You have most of the pieces.", "wall", "gatehouse", "tower", "keep", "watchtower", "trebuchet");
            S("country", "The countryside", "You have left them the footpath.", "crag", "grove", "fieldroll", "stonering", "viaduct");
            S("sky", "Things that were not things", "There were no labels for these, so you made some.", "cloud", "hill", "lakemoon", "snowcap");

            F("tooth", "Your first tooth", "thimble", .8, "You left it under the cushion. In the morning it was still there, and so was the cushion's owner.");
            F("button", "Four brass buttons", "watch", .9, "They came off a coat that was in a hurry.");
            F("letter", "A letter to the farmer", "book", 1, "It is from his sister. She says to watch out for small dragons.");
            F("shoppinglist", "A shopping list", "book", .8, "Eggs, flour, string, a bigger cat.");
            F("falseteeth", "Somebody's good teeth", "teacup", 1.2, "They were smiling when you took them and they are smiling now.");
            F("whistle", "A dog whistle", "key", .9, "You blew it. The dog has written back.");
            F("halfpie", "Half a pie", "pie", 1.1, "You were saving it. You had very little faith in yourself, and you were right.");
            F("spoon2", "Another spoon", "spoon", 1.2, "Not the first one. You would know the first one anywhere.");
            F("ear", "The bear's other ear", "teddy", 1.3, "He takes it very well.");
            F("map", "A map of the valley", "book", 1.3, "There is a mountain on it with eyelashes. You suppose somebody was bored.");
            F("snail", "A snail", "eggcup", .7, "It has been climbing the hoard since spring and would like you to stop adding to it.");
            F("medal", "A medal for bravery", "goblet", 1.4, "Awarded to the cat. It says what for, and it is you.");
            F("recipe", "A recipe for dragon", "book", .9, "It starts with first catch your dragon and has a jam stain after that.");
            F("umbrella", "Eleven umbrellas", "hat", 1.2, "You never took an umbrella. They have come of their own accord.");
            F("hen2", "An egg under everything", "eggcup", 1, "Nobody is saying anything, but the hen is looking at the ceiling.");
            F("diary", "The Mayor's diary", "book", 1.5, "Monday: nothing. Tuesday: nothing. Wednesday, in capitals: MY STATUE.");
            F("chess", "Nearly a chess set", "goblet", 1.3, "You are short of one bishop. There is a real one in town who is about the right shape.");
            F("glove", "One glove", "sock", .8, "The sock is very pleased. It had begun to feel like the only one.");
            F("coins", "Seven coins stuck together", "goblet", 1.6, "It was jam. It has always been jam.");
            F("flute", "A flute with a mouse in it", "candle", 1, "It plays rather well, if you blow and then apologise.");
            F("portrait", "A small portrait", "book", 1.4, "A lady with a hen. The hen has been painted by somebody better.");
            F("crumbs", "Eleven pounds of crumbs", "bread", .9, "Structural, as it turns out. You put most of them back.");
            F("parasol", "A lace parasol", "hat", 1.1, "You held it up for an hour. You felt marvellous and nobody saw.");
            F("invoice", "A bill for one barn door", "book", 1.2, "Addressed to The Dragon, The Hole, Under The Oak. They have found out where you live and sent stationery.");
            F("anchor", "A small anchor", "lantern", 1.3, "There is no boat on the end of it. There was, for a while.");
            F("trombone", "A trombone", "pan", 1.5, "The bandstand man has been asking. You have been practising. Both will have to stop.");
            F("clock", "A cuckoo clock", "watch", 1.4, "The cuckoo has moved in with the jackdaw, and it is not going well.");
            F("arrow", "Nine arrows, blunt", "candle", 1, "You had wondered what the ticking was.");
            F("knit", "A very long scarf", "yarn", 1.3, "Granny began it in the week you were the size of a chicken. She has kept up.");
            F("goldfish", "A goldfish, in a bowl", "teacup", 1.1, "Perfectly well. It thinks all this is the castle.");
            F("shell", "A piece of blue eggshell", "teacup", 1.7, "You know this one. You used to live in it.");
            F("ladder", "Half a ladder", "barrow", .9, "A thief was in here. He left without his half.");
            F("sword", "A sword, used as a bookmark", "key", 1.5, "Page nine. The knight was not enjoying it either.");
            F("moustache", "A spare moustache", "sock", 1.1, "For the Mayor, for best.");
            F("tickets", "Two tickets to the fair", "book", 1.3, "You took the fair as well, so it comes to the same thing.");
            F("lullaby", "A page of music", "book", 1.6, "Very low notes and very long ones. You find that you know how it goes.");
            F("scale", "A scale as big as a door", "pan", 1.8, "It is not yours. It is much too big to be yours.");
            F("marble", "One good marble", "thimble", 1, "There is a whole valley in it, upside down, with a very small dragon.");
            F("doorbell", "A doorbell", "bell", 1.2, "You tried it. Nobody came, but you did feel at home.");
            F("biscuit", "The last biscuit", "eggcup", 1.4, "You had told everybody there were none left. You had told yourself.");
            F("jar", "A jar marked NOT JAM", "jam", 1.2, "It is jam.");
            F("pressed", "A pressed flower", "book", .9, "Somebody picked it on a good day. You shut the book again, quite carefully.");
            F("cheese2", "A cheese you had given up on", "cheese", 1.2, "It has changed. So have you. There is no need to make it awkward.");
            F("catbell", "A very small bell", "thimble", 1, "It was the cat's. You remember now why you wanted it.");
            F("fine", "A fine", "book", 1.3, "For keeping a barn in a cave without a permit. The permit is two shillings.");
            F("comb", "A comb", "spectacles", .9, "You have no hair, so you ran it down your back. It played a scale.");
            F("soap", "A cake of soap", "cheese", .8, "It is not a cake. You found that out yesterday.");
            F("mittens", "Four mittens on a string", "sock", 1.2, "One for each foot. Somebody measured you while you were asleep.");
            F("stub", "The end of a candle", "candle", .8, "There is one wish left on it. You are saving it for something big.");
            F("thanks", "A thank-you letter", "book", 1.4, "It is from the scarecrow. The farmer wrote it down for him.");
            F("turnip", "A turnip", "apple", .7, "Nobody stole this. It was just here.");
            F("oar", "One oar", "candle", .9, "He went round in circles for a week before he wrote to ask.");
            F("wig", "The judge's wig", "yarn", 1.3, "You thought it was a sheep. The judge thought you were the weather.");
            F("compass", "A compass", "watch", 1.2, "It used to point north. It points at you now. It must be all the gold.");
            F("pea", "A dried pea", "thimble", .8, "It was right at the bottom. You had not slept properly since Tuesday.");
            F("violin", "A violin", "bread", 1.3, "You plucked it once. Three dogs came out, and a vicar.");
            F("stamps", "A stamp album", "book", 1.1, "One from every country there is. You had thought there was only this one.");
            F("chinaegg", "A china egg", "eggcup", 1.1, "Put there to encourage the hen. She saw through it at once, and sits on it out of pity.");
            F("dearmother", "A knight's letter home", "book", 1.4, "Dear Mother, it is bigger than they said. The food is good.");
            F("tap", "A tap", "key", .8, "Only the tap. Somewhere there is a kitchen with a strong opinion.");
            F("kite", "A kite", "hat", 1.2, "It spent two years in an oak. You fly it at night, when nobody is out.");
            F("toffee", "A toffee", "jam", 1.3, "It has been through the whole hoard and picked up two rings on the way.");
            F("timetable", "A timetable for the ferry", "book", 1, "It says the ferry is late. You looked out, and it was.");
            F("sampler", "Some needlework", "cushion", 1.2, "It says HOME SWEET HOLE. You can see where Granny tried another word first.");
            F("papercrown", "A paper crown", "hat", 1.4, "From somebody's birthday. It is the only crown that anybody ever gave you.");
            F("mousedoor", "A tiny front door", "teacup", 1, "You knocked. He says to come back when you are smaller.");
            F("plumstone", "A plum stone", "thimble", .7, "You planted it in the gold. You water it every day. You are not worried yet.");
            F("gong", "A dinner gong", "pan", 1.4, "You hit it once, and four men came out of the wood and washed their hands.");
            F("ransom", "A ransom note", "book", 1.3, "You had meant to send it. It says PLEASE, twice.");
            F("penny", "A penny from the well", "spoon", 1, "Somebody wished on it for a quiet summer. You feel bad about that one.");
            F("bluefeather", "A long blue feather", "candle", 1, "The jackdaw says that it is not his, and that he has never been asked such a thing.");
            F("bib", "A bib", "sock", 1.7, "There is a small dragon sewn on it. The bib is very old, and as big as a sail.");
            F("tape", "A tape measure", "yarn", 1.1, "You used to be one foot four. There is a pencil mark on the wall, quite low down.");
            F("poem", "A poem about you", "book", 1.5, "It rhymes dragon with wagon, and then, bravely, with dragon.");
        }
    }
}
