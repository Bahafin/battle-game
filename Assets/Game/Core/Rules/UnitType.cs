namespace BattleGame.Core.Rules
{
    public enum UnitType { Infantry, HeavyInfantry, Cavalry, Ranged }

    public sealed class UnitStats
    {
        public int MovePoints;
        public int Attack;
        public int Defense;
        public int Range;
        /// <summary>Extra attack percent when charging after moving at least one hex.</summary>
        public int ChargeBonus;
        /// <summary>Lower acts earlier in a turn.</summary>
        public int Initiative;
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

        public static UnitStats Stats(UnitType t)
        {
            switch (t)
            {
                case UnitType.HeavyInfantry: return Heavy;
                case UnitType.Cavalry: return Cav;
                case UnitType.Ranged: return RangedStats;
                default: return Inf;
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

        public static UnitType Parse(string s)
        {
            switch ((s ?? "").ToLowerInvariant())
            {
                case "heavy":
                case "heavyinfantry":
                case "heavy_infantry": return UnitType.HeavyInfantry;
                case "cavalry": return UnitType.Cavalry;
                case "ranged": return UnitType.Ranged;
                case "infantry": return UnitType.Infantry;
                default: throw new System.FormatException("Unknown unit type '" + s + "'");
            }
        }
    }
}
