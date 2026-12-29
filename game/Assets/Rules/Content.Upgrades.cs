namespace Bttb.Rules
{
    public static partial class Content
    {
        static partial void More() { Buys(); Words(); }
        static void Buys()
        {
            const Branch W = Branch.Wear, G = Branch.Grow, D = Branch.Den, F = Branch.Folk;
            // act, branch, id, name, cost, changes the verb, what it does, line, needs, or, model
            U(1, G, "claw1", "Longer toes", 2, false, "Lift bigger things.", "They came in overnight. You have been clicking them on the floor.");
            U(1, W, "scarf", "Sock scarf", 11, true, "Warm in the wind: let go and you glide on without sinking.", "It was a sock on Monday.", model: "scarf");
            U(1, G, "claw2", "Second set of claws", 26, true, "Carry two things at once.", "One for now and one for later.", needs: "claw1");
            U(1, W, "colander", "Colander helmet", 50, true, "Brooms, cats and doors bounce off. You do not tumble.", "The holes are for thinking.", model: "colander");
            U(1, D, "ledge", "Somewhere to sit", 40, false, "The hoard earns while you are out.", "The hoard likes to be looked at while you are out.");
            U(1, G, "stoop", "Folded wings", 65, true, "Dive fast and you can lift half as much again.", "Tuck everything in and think of a brick.");
            U(1, G, "fire1", "Hiccup", 105, true, "A small flame. Lights braziers, and cooks what it touches.", "You were as surprised as the curtain.");
            U(1, W, "goggles", "Farmer's spectacles", 80, true, "The best thing near you glints.", "Everything has edges. Some of the edges are silver.", model: "goggles");
            U(1, G, "wing1", "Proper wings", 130, true, "A big flap: a burst of speed whenever you like.", "You knocked over a chair just standing up.");

            U(2, G, "tail1", "A tail with opinions", 900, true, "Your tail grabs the thing next to the thing.", "It has started taking things without telling you.");
            U(2, W, "bags", "Boots for saddlebags", 1400, true, "Carry two more things.", "A pair at last. Both of them left feet.", model: "bags");
            U(2, G, "roar1", "Cough", 1700, true, "Shakes things loose and into the air.", "Something was stuck. It was a noise.");
            U(2, D, "shovel", "Dig", 380, true, "Dig in the hoard for things you forgot.", "You buried things for later. This is later.");
            U(2, F, "jackdaw1", "A jackdaw", 620, true, "Brings home little things by itself.", "He says he was just passing. He has been just passing for three days.", model: "jackdaw");
            U(2, D, "nest", "A proper nest", 1100, false, "Sleeping on the hoard earns three times as much.", "Socks, hay, one banner, no draught.");
            U(2, G, "again", "And another", 2100, true, "After a grab the next swoop is quicker, and each one in a row is worth more.", "It is very hard to steal just one.");
            U(2, W, "cape", "Tablecloth cape", 2900, true, "Hang still in the air for as long as you like.", "It still says Happy Anniversary along the hem.", or: "plates", model: "cape");
            U(2, W, "plates", "Pan-lid plates", 2900, true, "Arrows and pitchforks bounce off, and so do you, off anything.", "You clank. It is a small price, and so were the lids.", or: "cape", model: "plates");
            U(2, G, "lob", "Lob", 5200, true, "Throw everything home from far away.", "Your aim is excellent. Your cave has asked you to call out first.");
            U(2, G, "claw3", "Grown-up claws", 3800, false, "Lift things nearly as big as you.", "They leave marks on the doorstep. Nobody has complained about the doorstep.", needs: "claw2");
            U(2, G, "fire2", "Proper fire", 7500, true, "A long flame. Cook things before you grab them, or a whole row at once.", "You singed your eyebrows. You did not know you had eyebrows, and now you don't.", needs: "fire1");

            U(3, W, "collar", "Church bell collar", 15e3, true, "Every swoop rings. People look up, and things jump.", "It used to tell people when to go to church. Now it tells them when to go home.", model: "collar");
            U(3, G, "skim", "Flat stomach", 18e3, true, "Skim the water: you go faster, and fish jump in.", "The river tickles.");
            U(3, W, "tailvane", "Weathervane tail", 22e3, true, "Turn on a sixpence, and catch every updraft.", "You always know where north is. It has not come up yet.", model: "tailvane");
            U(3, D, "smelter", "Embers under the pile", 27e3, false, "The hoard smelts itself. Shiny things keep earning more.", "It ticks at night, like an oven cooling down.", or: "larder");
            U(3, D, "larder", "Larder", 27e3, false, "Food matures. Tasty things keep earning more.", "The cheese has been promoted.", or: "smelter");
            U(3, F, "jackdaw2", "The rest of the jackdaws", 38e3, true, "A whole flock, and they go further.", "They had a meeting. You were the meeting.", needs: "jackdaw1", model: "jackdaw");
            U(3, F, "goosecart", "Goose cart", 72e3, true, "The village sends a cart. It is easier for everybody.", "The geese pull and the village waves. Everybody says it was the geese's idea.", model: "goose");
            U(3, G, "magnet", "Static", 225e3, true, "Small things stick to you as you fly past.", "You rubbed against a sheep for an hour. The sheep has not said anything.");
            U(3, G, "gust", "Storm flap", 310e3, true, "Your big flap throws things up where you can catch them.", "The washing is now in the next parish.", needs: "wing1");
            U(3, G, "belly", "Elastic belly", 400e3, true, "Swallow one thing whole. It weighs nothing until you get home.", "You can feel it going round.");
            U(3, D, "shelf", "A shelf for the good ones", 155e3, false, "One of each kind is kept. Every full shelf makes everything worth more.", "You dust it. You, a dragon, own a duster.");
            U(3, W, "trousers", "The miller's trousers", 12e3, true, "Deep pockets. Carry one more thing.", "He has written to say you can keep them.");
            U(3, G, "span", "Elbow room", 32e3, false, "Longer wings. The valley gets a quarter smaller.", "You used to fit under the table. You used to fit in the teapot.");
            U(3, D, "sieve", "A garden sieve", 50e3, false, "Dig twice as often, and turn up better things.", "Coins stay in, gravel falls out. You stay in as well.", needs: "shovel");
            U(3, D, "winks", "Forty winks", 105e3, true, "You grow in your sleep, as you were always told.", "You woke up and the cave was tighter.");

            U(4, W, "crownhat", "Somebody's crown", 600e3, true, "Fly low and people bow, and leave things out for you.", "The king says he was going to get a smaller one anyway.", model: "crownhat");
            U(4, G, "smash", "Shoulder", 900e3, true, "Dive through big things to break them into pieces.", "You said excuse me first.", or: "grip");
            U(4, G, "grip", "Gentle grip", 900e3, true, "Lift things bigger than you, if you take your time.", "Like a cat with a kitten, if the kitten had a chimney.", or: "smash");
            U(4, G, "roar2", "Roar", 1.3e6, true, "Everything loose jumps. Everyone runs, and leaves what they were carrying.", "They heard it in the next valley, and wrote to ask if you were all right.", needs: "roar1");
            U(4, W, "taillamp", "Tail lantern", 1.6e6, true, "Glows. Finds the things worth most, near and far.", "For reading, mostly.", model: "taillamp");
            U(4, F, "knight", "A retired knight", 3.2e6, true, "Carries the middling things home for you. Bad knees, good heart.", "Sir Clement. He came to slay you in the spring, and stayed for the chairs.", model: "knight");
            U(4, D, "mirror", "A very big mirror", 3.7e6, false, "The hoard looks twice as big, and so earns twice as much.", "It is a nice surprise every time.");
            U(4, G, "wing2", "Storm wings", 4.2e6, true, "Your big flap never runs out.", "You turned over in bed and it rained in town.", needs: "gust");
            U(4, D, "quilt", "All the quilts", 2.4e6, false, "Sleep up to a whole day without missing anything.", "Eleven of them, by eleven grandmothers who are not speaking.");
            U(4, D, "guestbook", "A guest book", 680e3, true, "The first of every kind is worth eight times as much, not three.", "Everything has to sign. The sheep made a very fair try.");
            U(4, G, "deadfall", "Dead drop", 750e3, true, "Dive fast and lift nearly twice as much.", "For a moment nobody can see you. Then everybody can.", needs: "stoop");
            U(4, D, "salt", "A cellar of salt", 1e6, false, "Cooked things are worth three times as much, not twice.", "The whole cellar, stairs and all. You take large pinches.");
            U(4, W, "marquee", "A marquee for a satchel", 1.15e6, true, "Carry two more things.", "There was a wedding in it. There still is, a bit.", needs: "bags");
            U(4, G, "static2", "Wool socks", 1.45e6, true, "Bigger things stick to you, from further away.", "Four of them. You shuffle.", needs: "magnet");
            U(4, D, "doormat", "A doormat", 2e6, true, "Come home with your claws full, and the whole load is worth half as much again.", "It says WELCOME. It was at somebody else's door, but it said it to you.");
            U(4, G, "chew", "Table manners", 2.8e6, false, "You chew now. Everything grows you a third more.", "Your mother would be proud. She is closer than you think.");
            U(4, G, "longway", "The long way round", 5.4e6, true, "Far flights count for a good deal more.", "There is always something nice just past the last nice thing.");
            U(4, D, "liein", "A lie-in", 7.6e6, true, "Sleep first: the next load home counts twice.", "You have never once been sorry that you had one.");

            U(5, F, "festival", "Festival committee", 4.8e6, true, "They celebrate you now. Gifts pile up in every square.", "There is a subcommittee for bunting. There was a vote.", model: "maypole");
            U(5, G, "fire3", "Furnace", 7.5e6, true, "Your fire reaches the next hill and cooks everything in between.", "You lit a candle on a windowsill from the next hill. Show-off.", needs: "fire2");
            U(5, G, "echo", "Second helpings", 8.5e6, true, "Swoop once, take two.", "You were not hungry. That has never been the point.");
            U(5, F, "ferryman", "The ferryman", 7e6, true, "A barge of tribute, every few minutes.", "He will not take a coin for it. He does take the scenic route.", model: "barge");
            U(5, D, "snore", "Your mother's snoring", 9.5e6, true, "Warm air rises from the mountain. The whole valley is an updraft.", "She has not turned over in nine hundred years. Every bird in the valley is grateful.");
            U(5, G, "sails", "Wings like weather", 4.4e6, false, "Faster by a quarter. It takes your shadow a minute to go by.", "Two farms have asked you to pass on the other side on washing day.", needs: "span");
            U(5, W, "pocket", "A river barge for a pocket", 5.2e6, true, "Carry two more things.", "The bargeman is still in it. He says it is steady work.", needs: "marquee");
            U(5, D, "lake", "The lake, for a mirror", 5.8e6, false, "The hoard looks twice as big again, and so it is.", "On still mornings you cannot tell which of you is richer.", needs: "mirror");
            U(5, F, "bunting", "Four miles of bunting", 6.4e6, true, "Everyone who helps you brings twice as much.", "It goes all the way to your door. It is mostly trousers.");
            U(5, G, "breakfast", "Second breakfast", 8e6, false, "Everything grows you half as much again.", "Also lunch.", needs: "chew");
            U(5, D, "cabinet", "The good cabinet", 9e6, false, "Every full shelf counts double.", "It has a glass door. You have only walked into it twice.", needs: "shelf");
            U(5, G, "encore", "Encore", 14e6, true, "Swoops in a row are worth far more, and more again.", "People have begun to clap. Some of it may be relief.", needs: "again");
        }
    }
}
