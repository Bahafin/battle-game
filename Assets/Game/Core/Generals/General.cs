using System.Collections.Generic;
using BattleGame.Core.Data;

namespace BattleGame.Core.Generals
{
    /// <summary>Battle eras (generals.md 2.3). The era of a battle is separate from the sold pack.</summary>
    public static class Eras
    {
        public const string Ancient = "ancient", Medieval = "medieval", EarlyModern = "earlymodern", Napoleonic = "napoleonic", Modern = "modern";
        public static readonly string[] All = { Ancient, Medieval, EarlyModern, Napoleonic, Modern };
        public static bool IsKnown(string era) => System.Array.IndexOf(All, era) >= 0;
    }

    /// <summary>A battle and side that the general historically commanded (the home bonus).</summary>
    public sealed class HomeRef
    {
        public string Battle;
        public int Side;
    }

    public enum AbilityTarget { None, Own, Enemy }

    /// <summary>
    /// The once-per-battle ability. One mechanism: a set of formations (the side, one formation, or those within Radius of
    /// one), a ModifierSet for Turns turns, and optional instant effects.
    /// </summary>
    public sealed class GeneralAbility
    {
        public string Name;
        public AbilityTarget Target;
        /// <summary>The chosen formation must belong to this scope (e.g. Cavalry, Firearm); null = any.</summary>
        public ModScope? Requires;
        /// <summary>Own target: formations within this many hexes of the chosen one are affected too (0 = only the chosen one). Enemy target: the chosen enemy must be within this many hexes of one of your formations (0 = 3).</summary>
        public int Radius;
        /// <summary>Turns the ModifierSet stays on, counting the turn it is used (1-2).</summary>
        public int Turns = 1;
        public ModifierSet Mods = new ModifierSet();
        /// <summary>H23: morale gained at once, up to StartMorale + 10 and 100.</summary>
        public int MoraleInstant;
        /// <summary>H21: the chosen enemy's order is replaced by Hold (declared holding is not changed).</summary>
        public bool DropOrder;
        /// <summary>H22: affected formations in contact turn to face their strongest adjacent enemy.</summary>
        public bool FaceEnemy;
    }

    /// <summary>When the AI uses this general's ability: "firstContact", "lowestMorale" or "turn" (with Turn).</summary>
    public sealed class AiUse
    {
        public const string FirstContact = "firstContact", LowestMorale = "lowestMorale", AtTurn = "turn";
        public string Trigger = FirstContact;
        public int Turn;
    }

    public sealed class General
    {
        public string Id;
        public string Name;
        public string Era;
        /// <summary>
        /// Store product id, always com.refought.game.general.&lt;id&gt; (every general has one, free or not, so a general can be
        /// moved between free and paid without editing the record). Which generals are free lives in offers.json, not here.
        /// </summary>
        public string Product;
        public const string ProductPrefix = "com.refought.game.general.";
        public List<HomeRef> Home = new List<HomeRef>();
        public ModifierSet Passive = new ModifierSet();
        public GeneralAbility Ability;
        public AiUse AiUse = new AiUse();

        public bool IsHome(string battleId, int side)
        {
            foreach (var h in Home) if (h.Battle == battleId && h.Side == side) return true;
            return false;
        }

        public override string ToString() => Id;
    }

    /// <summary>The generals of one revision, in file order.</summary>
    public sealed class GeneralCatalog
    {
        public int Rev;
        public readonly List<General> Generals = new List<General>();

        public General Find(string id)
        {
            if (id == null) return null;
            foreach (var g in Generals) if (g.Id == id) return g;
            return null;
        }
    }

    /// <summary>Era and home bonuses and how a side's passive set is built (generals.md 2.3).</summary>
    public static class GeneralRules
    {
        public const int EraDealtPercent = 101, EraStartMorale = 0, HomeStartMorale = 0;

        public static ModifierSet EraBonus() => new ModifierSet { All = EraDealtPercent, StartMoraleAdd = EraStartMorale };
        public static ModifierSet HomeBonus() => new ModifierSet { StartMoraleAdd = HomeStartMorale };

        /// <summary>Passive + era (battle era equals the general's) + home (the battle and side match the general's home list).</summary>
        public static ModifierSet SetFor(General g, string battleEra, string battleId, int side)
        {
            var set = ModifierSet.Combine(g.Passive, null);
            if (battleEra != null && battleEra == g.Era) set = ModifierSet.Combine(set, EraBonus());
            if (g.IsHome(battleId, side)) set = ModifierSet.Combine(set, HomeBonus());
            return set;
        }

        /// <summary>The worst case a general can reach in a battle: era and home both apply.</summary>
        public static ModifierSet WorstCase(General g) => ModifierSet.Combine(ModifierSet.Combine(g.Passive, EraBonus()), HomeBonus());
    }

    /// <summary>The generals fielded in one battle: who leads each side and the resulting per-side passive sets.</summary>
    public sealed class BattleGenerals
    {
        public readonly General[] Leader = new General[2];
        /// <summary>Passive + era + home, or null where the side has no general.</summary>
        public readonly ModifierSet[] Passive = new ModifierSet[2];

        public static BattleGenerals Build(BattleDefinition def, General side0, General side1)
        {
            var b = new BattleGenerals();
            var leaders = new[] { side0, side1 };
            for (int i = 0; i < 2; i++)
            {
                b.Leader[i] = leaders[i];
                if (leaders[i] != null) b.Passive[i] = GeneralRules.SetFor(leaders[i], def.Era, def.Id, i);
            }
            return b;
        }

        public bool Any => Leader[0] != null || Leader[1] != null;
    }
}
