namespace Bttb.Rules
{
    public static partial class Content
    {
        static partial void More()
        {
            const Branch W = Branch.Wear, G = Branch.Grow, D = Branch.Den, F = Branch.Folk;
            // act, branch, id, name, cost, changes the verb, what it does, line, needs, or, model
            U(1, G, "claw1", "Longer toes", 6, false, "Lift bigger things.");
            U(1, W, "scarf", "Sock scarf", 10, true, "Warm in the wind: let go and you glide on without sinking.", model: "scarf");
            U(1, G, "claw2", "Second set of claws", 24, true, "Carry two things at once.", needs: "claw1");
            U(1, W, "colander", "Colander helmet", 40, true, "Brooms, cats and doors bounce off. You do not tumble.", model: "colander");
            U(1, D, "ledge", "Somewhere to sit", 30, false, "The hoard earns while you are out.");
            U(1, G, "stoop", "Folded wings", 60, true, "Dive fast and you can lift half as much again.");
            U(1, G, "fire1", "Hiccup", 90, true, "A small flame. Lights braziers, and cooks what it touches.");
            U(1, W, "goggles", "Farmer's spectacles", 70, true, "The best thing near you glints.", model: "goggles");
            U(1, G, "wing1", "Proper wings", 110, true, "A big flap: a burst of speed whenever you like.");

            U(2, G, "tail1", "A tail with opinions", 200, true, "Your tail grabs the thing next to the thing.");
            U(2, W, "bags", "Boots for saddlebags", 320, true, "Carry two more things.", model: "bags");
            U(2, G, "roar1", "Cough", 380, true, "Shakes things loose and into the air.");
            U(2, D, "shovel", "Dig", 260, true, "Dig in the hoard for things you forgot.");
            U(2, F, "jackdaw1", "A jackdaw", 300, true, "Brings home little things by itself.", model: "jackdaw");
            U(2, D, "nest", "A proper nest", 420, false, "Sleeping on the hoard earns three times as much.");
            U(2, G, "again", "And another", 600, true, "After a grab the next swoop is quicker, and each one in a row is worth more.");
            U(2, W, "cape", "Tablecloth cape", 700, true, "Hang still in the air for as long as you like.", or: "plates", model: "cape");
            U(2, W, "plates", "Pan-lid plates", 700, true, "Arrows and pitchforks bounce off, and so do you, off anything.", or: "cape", model: "plates");
            U(2, G, "lob", "Lob", 900, true, "Throw everything home from far away.");
            U(2, G, "claw3", "Grown-up claws", 800, false, "Lift things nearly as big as you.", needs: "claw2");
            U(2, G, "fire2", "Proper fire", 1200, true, "A long flame. Cook things before you grab them, or a whole row at once.", needs: "fire1");

            U(3, W, "collar", "Church bell collar", 4e3, true, "Every swoop rings. People look up, and things jump.", model: "collar");
            U(3, G, "skim", "Flat stomach", 5e3, true, "Skim the water: you go faster, and fish jump in.");
            U(3, W, "tailvane", "Weathervane tail", 6e3, true, "Turn on a sixpence, and catch every updraft.", model: "tailvane");
            U(3, D, "smelter", "Embers under the pile", 7e3, false, "The hoard smelts itself. Shiny things keep earning more.", or: "larder");
            U(3, D, "larder", "Larder", 7e3, false, "Food matures. Tasty things keep earning more.", or: "smelter");
            U(3, F, "jackdaw2", "The rest of the jackdaws", 9e3, true, "A whole flock, and they go further.", needs: "jackdaw1", model: "jackdaw");
            U(3, F, "goosecart", "Goose cart", 12e3, true, "The village sends a cart. It is easier for everybody.", model: "goose");
            U(3, G, "magnet", "Static", 14e3, true, "Small things stick to you as you fly past.");
            U(3, G, "gust", "Storm flap", 18e3, true, "Your big flap throws things up where you can catch them.", needs: "wing1");
            U(3, G, "belly", "Elastic belly", 20e3, true, "Swallow one thing whole. It weighs nothing until you get home.");
            U(3, D, "shelf", "A shelf for the good ones", 16e3, false, "One of each kind is kept. Every full shelf makes everything worth more.");

            U(4, W, "crownhat", "Somebody's crown", 90e3, true, "Fly low and people bow, and leave things out for you.", model: "crownhat");
            U(4, G, "smash", "Shoulder", 110e3, true, "Dive through big things to break them into pieces.", or: "grip");
            U(4, G, "grip", "Gentle grip", 110e3, true, "Lift things bigger than you, if you take your time.", or: "smash");
            U(4, G, "roar2", "Roar", 140e3, true, "Everything loose jumps. Everyone runs, and leaves what they were carrying.", needs: "roar1");
            U(4, W, "taillamp", "Tail lantern", 160e3, true, "Glows. Finds the things worth most, near and far.", model: "taillamp");
            U(4, F, "knight", "A retired knight", 200e3, true, "Carries the middling things home for you. Bad knees, good heart.", model: "knight");
            U(4, D, "mirror", "A very big mirror", 220e3, false, "The hoard looks twice as big, and so earns twice as much.");
            U(4, G, "wing2", "Storm wings", 260e3, true, "Your big flap never runs out.", needs: "gust");
            U(4, D, "quilt", "All the quilts", 180e3, false, "Sleep up to a whole day without missing anything.");

            U(5, F, "festival", "Festival committee", 2.4e6, true, "They celebrate you now. Gifts pile up in every square.", model: "maypole");
            U(5, G, "fire3", "Furnace", 3e6, true, "Your fire reaches the next hill and cooks everything in between.", needs: "fire2");
            U(5, G, "echo", "Second helpings", 4e6, true, "Swoop once, take two.");
            U(5, F, "ferryman", "The ferryman", 3.4e6, true, "A barge of tribute, every few minutes.", model: "barge");
            U(5, D, "snore", "Your mother's snoring", 5e6, true, "Warm air rises from the mountain. The whole valley is an updraft.");
        }
    }
}
