using System.Collections.Generic;

namespace Bttb.Rules
{
    /// <summary>What a thing is loved for. Each hoard style doubles one of them.</summary>
    public enum Flavour { Gleam, Cosy, Tasty }

    /// <summary>Something that can be stolen. H is its longest side in metres and decides everything: what can lift it, what it is worth, how much it grows you.</summary>
    public sealed class ItemKind
    {
        public string Id, Name, Line; public int Act; public double H, Worth; public Flavour Kind;
        /// <summary>Fire does something to it: it melts (gleam) or roasts (tasty) and is worth twice as much.</summary>
        public bool Cooks;
        /// <summary>Alive: it runs, hops or swims away, complains when carried, and wanders off the hoard later.</summary>
        public bool Alive;
        public int Index; public string Model => Id;
    }

    public enum Branch { Wear, Grow, Den, Folk }

    /// <summary>One thing to wear, grow, build or befriend. Effects are read from Perks, never from here.</summary>
    public sealed class Upgrade
    {
        public string Id, Name, Does, Line; public Branch Branch; public int Act; public double Cost; public string Needs;
        /// <summary>The two of an either/or pair name each other. Owning one closes the other until it is refunded.</summary>
        public string Or;
        /// <summary>True when it changes how you play, not how much.</summary>
        public bool Verb;
        /// <summary>Model shown for it in the den. Empty: the den shows Icon on a slate instead.</summary>
        public string Model;
        public int Index;
    }

    public sealed class SkinDef { public string Id, Name, Rule, Line; public int Shed; public uint Back, Belly, Membrane, Horn; }
    public sealed class ActDef { public int N; public string Id, Title, Sub; public double From, To; }

    /// <summary>Everything the game contains, as tables. The balance bot and the game read the same ones.</summary>
    public static partial class Content
    {
        public static readonly List<ItemKind> Items = new(); public static readonly List<Upgrade> Upgrades = new(); public static readonly List<SkinDef> Skins = new(); public static readonly List<ActDef> Acts = new();
        static readonly Dictionary<string, ItemKind> item = new(); static readonly Dictionary<string, Upgrade> up = new();
        public static ItemKind Item(string id) => id != null && item.TryGetValue(id, out var k) ? k : null; public static Upgrade Up(string id) => id != null && up.TryGetValue(id, out var k) ? k : null;

        static void I(int act, string id, string name, double h, Flavour f, bool cooks = false, bool alive = false, string line = "") { var k = new ItemKind { Id = id, Name = name, Act = act, H = h, Kind = f, Cooks = cooks, Alive = alive, Line = line, Index = Items.Count }; Items.Add(k); item[id] = k; }
        static void U(int act, Branch b, string id, string name, double cost, bool verb, string does, string line = "", string needs = null, string or = null, string model = null) { var u = new Upgrade { Id = id, Name = name, Act = act, Branch = b, Cost = cost, Verb = verb, Does = does, Line = line, Needs = needs, Or = or, Model = model, Index = Upgrades.Count }; Upgrades.Add(u); up[id] = u; }

        static Content()
        {
            const Flavour G = Flavour.Gleam, C = Flavour.Cosy, T = Flavour.Tasty;
            Acts.Add(new ActDef { N = 1, Id = "windowsills", Title = "Windowsills", Sub = "You are the size of a chicken.", From = .4, To = 1.4 });
            Acts.Add(new ActDef { N = 2, Id = "farmyard", Title = "The Farmyard", Sub = "The cat has stopped laughing.", From = 1.4, To = 6 });
            Acts.Add(new ActDef { N = 3, Id = "market", Title = "The Market Town", Sub = "They have started locking up the bells.", From = 6, To = 25 });
            Acts.Add(new ActDef { N = 4, Id = "castle", Title = "The Castle", Sub = "Bigger than the barn.", From = 25, To = 100 });
            Acts.Add(new ActDef { N = 5, Id = "mountain", Title = "The Mountain", Sub = "It is breathing.", From = 100, To = 420 });
            Acts.Add(new ActDef { N = 6, Id = "giving", Title = "Giving Back", Sub = "Everything you give makes you smaller.", From = 420, To = .4 });
            Acts.Add(new ActDef { N = 7, Id = "summer", Title = "The Long Summer", Sub = "Any size you like.", From = .4, To = 420 });

            // Act 1. Windowsills and doorsteps.
            I(1, "spoon", "Silver spoon", .20, G, true); I(1, "teacup", "Teacup", .13, C); I(1, "teapot", "Teapot", .28, C); I(1, "pan", "Copper pan", .50, G, true); I(1, "candle", "Candle", .22, C); I(1, "key", "Key to something", .16, G, true); I(1, "watch", "Pocket watch", .13, G, true); I(1, "spectacles", "Spectacles", .17, G);
            I(1, "eggcup", "Boiled egg", .11, T); I(1, "thimble", "Thimble", .07, G, true); I(1, "apple", "Apple", .12, T, true); I(1, "pie", "Cooling pie", .34, T, true); I(1, "cheese", "Cheese", .32, T, true); I(1, "yarn", "Ball of yarn", .18, C); I(1, "sock", "One sock", .32, C); I(1, "teddy", "Somebody's bear", .36, C); I(1, "boot", "Left boot", .38, C); I(1, "book", "Library book", .28, C); I(1, "jam", "Jam", .17, T); I(1, "bread", "Loaf", .36, T, true); I(1, "cushion", "Cushion", .42, C); I(1, "hat", "Sunday hat", .42, C); I(1, "mushroom", "Mushroom", .16, T, true); I(1, "basket", "Picnic basket", .5, T); I(1, "chest", "Somebody's treasure", .9, G);
            Item("chest").Worth = 60; // the only one in the valley, and it is what it looks like
            // Act 2. The farmyard.
            I(2, "lantern", "Lantern", .42, G); I(2, "goblet", "Christening cup", .24, G, true); I(2, "cake", "Birthday cake", .34, T); I(2, "pumpkin", "Prize pumpkin", .65, T, true); I(2, "churn", "Milk churn", .95, T); I(2, "hen", "Hen", .48, C, false, true); I(2, "barrow", "Wheelbarrow", 1.6, G); I(2, "scarecrow", "Scarecrow", 2.1, C); I(2, "skep", "Beehive", .8, T); I(2, "barrel", "Barrel", .95, T); I(2, "hay", "Hay bale", 1.3, C); I(2, "sheep", "Sheep", 1.35, C, false, true); I(2, "pig", "Pig", 1.35, T, false, true); I(2, "laundry", "All the washing", 3.0, C); I(2, "weathervane", "Weathervane", 1.3, G, true); I(2, "cow", "Cow", 2.5, T, false, true); I(2, "cart", "Cart", 3.4, C);
            I(2, "sack", "Sack of flour", .8, T); I(2, "crate", "Crate", 1.0, C); I(2, "birdbath", "Birdbath", 1.1, G); I(2, "bench", "Garden bench", 1.7, C); I(2, "woodpile", "A winter of firewood", 1.8, C); I(2, "trough", "Trough", 1.8, T); I(2, "plough", "Plough", 2.0, G); I(2, "outhouse", "The smallest room", 2.4, C); I(2, "signpost", "Signpost", 2.6, G); I(2, "gate", "Field gate", 3.0, C);
            // Act 3. The market town and the river.
            I(3, "stall", "Market stall", 3.2, T); I(3, "rowboat", "Rowing boat", 3.7, C); I(3, "statue", "The Mayor, in bronze", 4.2, G, true); I(3, "bell", "Church bell", 1.7, G, true); I(3, "signboot", "Cobbler's boot", 1.9, G); I(3, "carriage", "Carriage", 4.4, G); I(3, "well", "Wishing well", 3.0, G); I(3, "haystack", "Haystack", 4.6, C); I(3, "appletree", "Apple tree", 5.5, T, true); I(3, "bandstand", "Bandstand", 7.5, C); I(3, "maypole", "Maypole", 8.0, C); I(3, "fountain", "Fountain", 4.8, G); I(3, "cottage", "Cottage", 9.0, C); I(3, "dovecote", "Dovecote", 8.0, T);
            I(3, "lamppost", "Lamp post", 3.2, G); I(3, "shed", "Potting shed", 4.5, C); I(3, "tent", "Soldiers' tent", 6, C); I(3, "banner", "The King's banner", 6, G); I(3, "granary", "Granary", 9, T); I(3, "forge", "The blacksmith's", 9, G); I(3, "townhouse_b", "Narrow house", 11, C);
            // Act 4. The castle, and everything you used to hide under.
            I(4, "townhouse_a", "Tall house", 12, C); I(4, "townhouse_c", "Taller house", 14, C); I(4, "mill", "Water mill", 15, T); I(4, "barge", "Barge of cheese", 15, T); I(4, "barn", "The barn", 17, C); I(4, "windmill", "Windmill", 19, T); I(4, "watchtower", "Watchtower", 18, C); I(4, "trebuchet", "Trebuchet", 14, G); I(4, "wall", "Castle wall", 20, G); I(4, "church", "Church", 28, G); I(4, "gatehouse", "Gatehouse", 24, G); I(4, "tower", "Round tower", 32, G); I(4, "bridge", "Bridge", 28, G); I(4, "keep", "The keep", 46, G); I(4, "inn", "The inn", 15, T); I(4, "townhall", "The Town Hall", 20, C);
            // Act 5. Things nobody had thought of as things.
            I(5, "abbey", "Abbey", 52, G); I(5, "crag", "Crag", 60, G); I(5, "grove", "A piece of forest", 62, C); I(5, "fieldroll", "A field, rolled up", 72, T); I(5, "viaduct", "Viaduct", 84, G); I(5, "cloud", "Cloud", 90, C); I(5, "hill", "Hill", 95, C); I(5, "snowcap", "The top of a mountain", 120, T); I(5, "lakemoon", "The moon off the lake", 42, G); I(5, "stonering", "Ring of stones", 26, G);

            // Skins: one of two at each shedding.
            Skins.Add(new SkinDef { Id = "first", Name = "First skin", Shed = 0, Rule = "The one you came in.", Line = "It came with you. It has been very patient.", Back = 0x3F7F5A, Belly = 0xE2C48A, Membrane = 0xD9673A, Horn = 0xE4D3AE });
            Skins.Add(new SkinDef { Id = "moss", Name = "Mossback", Shed = 1, Rule = "Little things come to you by themselves as you pass.", Line = "Things grow on you. Some of them have introduced themselves.", Back = 0x6C8A3A, Belly = 0xEBD9A0, Membrane = 0xE09A3C, Horn = 0xD8C8A0 });
            Skins.Add(new SkinDef { Id = "ember", Name = "Emberskin", Shed = 1, Rule = "Your claws are hot. Everything you grab is cooked on the way home.", Line = "You are not allowed near the haystacks, so you go at night.", Back = 0xA83E26, Belly = 0xF2C06A, Membrane = 0xFF7A2A, Horn = 0x4A342C });
            Skins.Add(new SkinDef { Id = "feather", Name = "Featherskin", Shed = 2, Rule = "Nothing you carry slows you down, and one more fits.", Line = "You are not sure you are still a dragon, but you are certainly not cold.", Back = 0x3E6E96, Belly = 0xF2E6D0, Membrane = 0x7FB6D8, Horn = 0xF0E2C4 });
            Skins.Add(new SkinDef { Id = "iron", Name = "Ironskin", Shed = 2, Rule = "Dive through big things and they break into pieces you can carry.", Line = "It creaks when you sit down. So does whatever you sit on.", Back = 0x5A5E66, Belly = 0xC9B48A, Membrane = 0xB0603A, Horn = 0xD8A84A });
            Skins.Add(new SkinDef { Id = "moon", Name = "Moonskin", Shed = 3, Rule = "Every thing you steal leaves an echo you can steal again.", Line = "If you hold a wing up to the light, you can see last night through it.", Back = 0x6E6AA0, Belly = 0xE8E4F4, Membrane = 0xB8A8F0, Horn = 0xF4F0E0 });
            Skins.Add(new SkinDef { Id = "storm", Name = "Stormskin", Shed = 3, Rule = "Your big flap grabs everything around you at once.", Line = "All the sheep nearby have become slightly rounder.", Back = 0x2A3E5E, Belly = 0xF0D070, Membrane = 0x4FA0C8, Horn = 0xF2E8C8 });

            More(); foreach (var k in Items) if (k.Worth == 0) k.Worth = System.Math.Pow(k.H / .2, 1.7);
        }
        /// <summary>Upgrades and their prices: Content.Upgrades.cs. Lines of text, shelves and finds: Content.Words.cs.</summary>
        static partial void More();
    }
}
