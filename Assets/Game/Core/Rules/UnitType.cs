namespace BattleGame.Core.Rules
{
    /// <summary>The four counter classes. Every unit profile belongs to one; the counter matrix is indexed by class.</summary>
    public enum UnitType { Infantry, HeavyInfantry, Cavalry, Ranged }

    public sealed class UnitStats
    {
        public int MovePoints;
        public int Attack;
        public int Defense;
        public int Range;
        /// <summary>Extra attack percent when charging after moving at least one hex.</summary>
        public int ChargeBonus;
        /// <summary>Lower acts earlier in a turn (0-3).</summary>
        public int Initiative;
    }

    /// <summary>
    /// What a unit is: a counter class, its numbers and its traits. Rules test traits, never profile ids, so new
    /// eras add profiles without touching the combat code. The four ancient profiles carry exactly the old numbers
    /// and traits, so ancient battles behave identically (see docs/design/era-engine-extensions.md section 1).
    /// </summary>
    public sealed class UnitProfile
    {
        /// <summary>The name used in battle files ("musketeers").</summary>
        public readonly string Id;
        public readonly UnitType Class;
        public readonly UnitStats Stats;
        /// <summary>Mounted move costs, 2-step withdraw, cuts down routers.</summary>
        public readonly bool Mounted;
        /// <summary>A frontal charge into this unit gets no charge bonus.</summary>
        public readonly bool Spear;
        /// <summary>Attack or Hold at distance 1 is a volley (fire), not melee; Charge is still melee.</summary>
        public readonly bool Firearm;
        /// <summary>Artillery: cannot strike after moving, fires at range 1-3 with falloff, morale shock, canister.</summary>
        public readonly bool Guns;
        /// <summary>A Range > 1 unit that may still Charge into melee (horse archers).</summary>
        public readonly bool CanChargeFromRange;
        /// <summary>Multiplies the striker's fighting strength (guns: few men, much damage).</summary>
        public readonly int FirepowerPercent;
        /// <summary>Forms square when it holds with enemy horse nearby: safe from horse, a target for guns (see Combat.SquareRadius).</summary>
        public readonly bool Square;
        /// <summary>War elephants: take more from missiles, panic when hit by them, and stampede through friends when they break (see Combat.ElephantVsMissilesPercent).</summary>
        public readonly bool Elephant;

        public UnitProfile(string id, UnitType cls, UnitStats stats, bool mounted = false, bool spear = false, bool firearm = false,
            bool guns = false, bool canChargeFromRange = false, int firepowerPercent = 100, bool square = false, bool elephant = false)
        {
            Id = id; Class = cls; Stats = stats; Mounted = mounted; Spear = spear; Firearm = firearm; Guns = guns;
            CanChargeFromRange = canChargeFromRange; FirepowerPercent = firepowerPercent; Square = square; Elephant = elephant;
        }

        /// <summary>True for the four profiles of the original game (no gunpowder rules apply to them).</summary>
        public bool IsAncient => this == UnitRules.InfantryProfile || this == UnitRules.HeavyProfile || this == UnitRules.CavalryProfile || this == UnitRules.RangedProfile;

        public override string ToString() => Id;
    }

    /// <summary>
    /// Unit rules live in code (they are the game's rules, the same in every battle).
    /// Counter system: cavalry beats ranged, ranged beats heavy infantry, heavy infantry beats cavalry.
    /// Line infantry is the generalist.
    /// </summary>
    public static class UnitRules
    {
        static readonly UnitStats Inf = new UnitStats { MovePoints = 4, Attack = 10, Defense = 10, Range = 1, ChargeBonus = 20, Initiative = 2 };
        static readonly UnitStats Heavy = new UnitStats { MovePoints = 3, Attack = 12, Defense = 14, Range = 1, ChargeBonus = 10, Initiative = 3 };
        static readonly UnitStats Cav = new UnitStats { MovePoints = 8, Attack = 12, Defense = 8, Range = 1, ChargeBonus = 60, Initiative = 0 };
        static readonly UnitStats RangedStats = new UnitStats { MovePoints = 4, Attack = 7, Defense = 6, Range = 2, ChargeBonus = 0, Initiative = 1 };

        public static readonly UnitProfile InfantryProfile = new UnitProfile("infantry", UnitType.Infantry, Inf);
        public static readonly UnitProfile HeavyProfile = new UnitProfile("heavy", UnitType.HeavyInfantry, Heavy, spear: true);
        public static readonly UnitProfile CavalryProfile = new UnitProfile("cavalry", UnitType.Cavalry, Cav, mounted: true);
        public static readonly UnitProfile RangedProfile = new UnitProfile("ranged", UnitType.Ranged, RangedStats);

        // Gunpowder profiles (Phase A). Starting values from the design doc; tuned only through battle data so far.
        public static readonly UnitProfile Musketeers = new UnitProfile("musketeers", UnitType.Infantry,
            new UnitStats { MovePoints = 4, Attack = 10, Defense = 9, Range = 1, ChargeBonus = 15, Initiative = 2 }, firearm: true);
        public static readonly UnitProfile PikeShot = new UnitProfile("pike_shot", UnitType.HeavyInfantry,
            new UnitStats { MovePoints = 3, Attack = 11, Defense = 13, Range = 1, ChargeBonus = 10, Initiative = 3 }, spear: true, firearm: true);
        public static readonly UnitProfile Artillery = new UnitProfile("artillery", UnitType.Ranged,
            new UnitStats { MovePoints = 2, Attack = 10, Defense = 4, Range = 3, ChargeBonus = 0, Initiative = 1 }, guns: true, firepowerPercent: 300);
        public static readonly UnitProfile HorseArchers = new UnitProfile("horse_archers", UnitType.Cavalry,
            new UnitStats { MovePoints = 8, Attack = 9, Defense = 7, Range = 2, ChargeBonus = 30, Initiative = 0 }, mounted: true, canChargeFromRange: true);

        // Napoleonic line infantry (Phase B): volleys like musketeers, sturdier, and it forms square against horse.
        public static readonly UnitProfile Line = new UnitProfile("line", UnitType.Infantry,
            new UnitStats { MovePoints = 4, Attack = 10, Defense = 10, Range = 1, ChargeBonus = 20, Initiative = 2 }, firearm: true, square: true);

        // War elephants (Zama). A cavalry-class shock unit that is not mounted (no cutting down of routers) and not a horse (no horse rules).
        public static readonly UnitProfile Elephants = new UnitProfile("elephants", UnitType.Cavalry,
            new UnitStats { MovePoints = 5, Attack = 14, Defense = 10, Range = 1, ChargeBonus = 70, Initiative = 0 }, elephant: true);

        public static readonly UnitProfile[] AllProfiles = { InfantryProfile, HeavyProfile, CavalryProfile, RangedProfile, Musketeers, PikeShot, Artillery, HorseArchers, Line, Elephants };

        public static UnitStats Stats(UnitType t) => ClassProfile(t).Stats;

        /// <summary>The ancient profile of a counter class (what a unit is when no profile was named).</summary>
        public static UnitProfile ClassProfile(UnitType t)
        {
            switch (t)
            {
                case UnitType.HeavyInfantry: return HeavyProfile;
                case UnitType.Cavalry: return CavalryProfile;
                case UnitType.Ranged: return RangedProfile;
                default: return InfantryProfile;
            }
        }

        // [attacker, defender] in percent. Order: Infantry, HeavyInfantry, Cavalry, Ranged.
        static readonly int[,] Counter =
        {
            { 100,  85, 100, 130 }, // Infantry
            { 120, 100, 140, 110 }, // Heavy infantry
            { 110,  70, 100, 150 }, // Cavalry
            { 110, 130,  90, 100 }, // Ranged
        };

        public static int CounterPercent(UnitType attacker, UnitType defender) => Counter[(int)attacker, (int)defender];

        /// <summary>The counter class for a battle-file type name (any profile name works).</summary>
        public static UnitType Parse(string s) => ParseProfile(s).Class;

        public static UnitProfile ParseProfile(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "heavy":
                case "heavyinfantry":
                case "heavy_infantry": return HeavyProfile;
                case "cavalry": return CavalryProfile;
                case "ranged": return RangedProfile;
                case "infantry": return InfantryProfile;
                case "musketeers": return Musketeers;
                case "pike_shot": return PikeShot;
                case "artillery": return Artillery;
                case "horse_archers": return HorseArchers;
                case "line": return Line;
                case "elephants": return Elephants;
                default: throw new System.FormatException("Unknown unit type '" + s + "'");
            }
        }
    }
}
