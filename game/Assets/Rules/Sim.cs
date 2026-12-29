using System;
using System.Collections.Generic;

namespace Bttb.Rules
{
    /// <summary>What the dragon can do right now. Worked out again by Sim whenever something is bought, refunded or shed. Everything in the game asks this and nothing else.</summary>
    public sealed class Perks
    {
        /// <summary>Lifts anything with H up to Lift x its own size; when diving fast, up to Lift x DiveLift.</summary>
        public double Lift = .55, DiveLift = 1, Speed = 1, Turn = 1, Growth = 1, WorthMul = 1, SleepMul = 1, OfflineHours = 8;
        public int Slots = 1;            // things carried in claws and bags
        public int Fire, Roar;           // 0 none, 1 small, 2 big, 3 furnace (fire only)
        public bool Glide, Helmet, Bounce, Boost, BoostFree, Gust, Hover, TailGrab, Again, Lob, Ring, Skim, Updraft, Belly, Smash, Slow, Crown, Goggles, Lamp, Dig, Echo, Weightless, HotClaws, Hum, StormGrab, Snore;
        /// <summary>Things up to this share of your size jump onto you as you pass (0 = off), from this many body lengths away.</summary>
        public double Magnet, MagnetRange = 2.5;
        public int Jackdaws; public bool Knight, GooseCart, Festival, Ferry;
        /// <summary>Read by the rules only: what helpers bring · what cooking multiplies · seconds between digs · worth per full shelf · hoard earnings · first of a kind · each swoop in a row · how much far flights count, and at most.</summary>
        public double HelpMul = 1, CookMul = 2, DigWait = 150, ShelfEach = 0, HoardMul = 1, FirstMul = 3, AgainMul = .1, HaulPow = .5, HaulMost = 2; public bool Rested, Ledge, FullLoad, SleepGrow, Smelter, Larder;
    }

    public enum HoardStyle { None, Gleaming, Cosy, Delicious }
    public enum EvKind { Glint, Grew, ActTurn, Bought, Refunded, ShedReady, Shed, FirstOfKind, ShelfDone, Brazier, Dug, Tribute, StyleSet, Woke, GaveBack, SpoonHome, Ended, /* you outgrew the den (or shed): D.Den changed, A = new den */ Moved }
    public struct Ev { public EvKind Kind; public string Id; /* FirstOfKind and Dug: B = 1 when it turned up inside something else you brought home */ public double A, B; }

    /// <summary>One thing brought home.</summary>
    public struct Loot { public ItemKind Kind; public bool Cooked, Swallowed, Echo; public int Streak; }
    /// <summary>Growth: metres gained. Haul: how much more it counted because it took a while to bring (1 = as usual). Full: the doormat bonus. Rested: the lie-in bonus.</summary>
    public struct Delivery { public double Glint, Growth, Haul; public int Count, Firsts; public bool Full, Rested; }
    public struct Find { public string Id, Name, Line, Model; public double Glint; }
    public sealed class Away { public double Seconds, Glint; public Find[] Finds; }
    public struct Goal { public string Id, Text; public double Progress; /* 0..1 */ public string Place; /* Valley place id, or null */ }

    /// <summary>All of the player's progress: only plain fields, so it can be written out and read back.</summary>
    public sealed class SaveData
    {
        public int Version = 1, Act = 1, Den, Sheds, Seed = 1; public double Mass, BestSize, Glint, HoardWorth, Lifetime, PlaySeconds, SkinCap; public HoardStyle Style;
        public List<string> Owned = new(), Skins = new() { "first" }, Seen = new(), Flags = new(); public Dictionary<string, int> Taken = new(), Hoard = new(); public List<int> Braziers = new(); public List<string> Dug = new();
        /// <summary>Last things put on the pile, newest last (ids, at most 400): what the pile is made of on screen.</summary>
        public List<string> Pile = new(); public int GiveStage; public string Kept; public long SavedAtUtc;
        /// <summary>Hoard by flavour · how far the smelter or larder has come (0..2) · play time of the next dig · dice thrown so far · awake seconds since the last load · seconds in this act or since the shed · how much slower than the plan this player usually is (1 = not) · full shelves · last visit of each helper · awake seconds since anything new happened · seconds slept since the last load.</summary>
        public double Quiet, Rest, Gleam, Cosy, Tasty, Ripe, DigAt, SinceLoad, ActTime, Help = 1; public int Rolls; public List<string> Shelves = new(); public Dictionary<string, double> Helped = new();
    }

    /// <summary>The rules: growth, money, upgrades, acts, shedding, the hoard, helpers, the ending. No Unity in here. OWNER: rules agent. The members below are the contract; everything behind them may change.</summary>
    public sealed partial class Sim
    {
        public SaveData D = new(); public Perks P = new(); public event Action<Ev> On; void Tell(EvKind k, string id = null, double a = 0, double b = 0) { if (k is EvKind.FirstOfKind or EvKind.Bought or EvKind.ShelfDone or EvKind.ActTurn or EvKind.Shed or EvKind.ShedReady or EvKind.Dug or EvKind.Brazier) D.Quiet = 0; On?.Invoke(new Ev { Kind = k, Id = id, A = a, B = b }); }

        // ---- size
        public const double Hatch = .4, Giant = 420;
        /// <summary>Length nose to tail in metres.</summary>
        public double Size => Hatch * Math.Pow(1 + D.Mass, 1 / 3.0);
        /// <summary>How long this skin lets you get.</summary>
        public double Cap { get; private set; } = 6;
        public ActDef Act => Content.Acts[Math.Clamp(D.Act, 1, 7) - 1];

        // ---- how scale feels: shared by flight, camera, sound and people
        public static double SpeedOf(double s) => 6.0 * Math.Sqrt(s / Hatch);
        public static double CamBack(double s) => 3.6 * s;
        /// <summary>What to compare the player to, for the HUD: "a goose", "a barn".</summary>
        public string Like => LikeOf(Size);
    }
}
